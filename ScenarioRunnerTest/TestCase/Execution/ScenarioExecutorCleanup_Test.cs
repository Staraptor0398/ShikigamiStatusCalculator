using FlaUI.Core.AutomationElements;
using FlaUI.UIA2;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScenarioRunner.Automation;
using ScenarioRunner.Automation.Definition;
using ScenarioRunner.Automation.Model;
using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Execution;
using ScenarioRunner.Log;
using ScenarioRunner.ScenarioFormat;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil;
using ScenarioRunnerTest.TestUtil.Waiting;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ScenarioRunnerTest.TestCase.Execution
{
	[TestClass]
	[DoNotParallelize]
	public class ScenarioExecutorCleanup_Test
	{
		private const string GUI_DIRECTORY_ENV = "RH01_GUI_TEST_DIRECTORY";

		[TestMethod]
		[TestCategory("RH01GuiIntegration")]
		[DataRow("Pass", true)]
		[DataRow("Fail", true)]
		[DataRow("Stop", true)]
		[DataRow("Timeout", true)]
		[DataRow("Pass", false)]
		public void Execute_CleanupPreservesContract(string mode, bool cleanupGuiOnExit)
		{
			string? sourceDirectory = Environment.GetEnvironmentVariable(GUI_DIRECTORY_ENV);

			if (string.IsNullOrWhiteSpace(sourceDirectory))
			{
				Assert.Inconclusive($"{GUI_DIRECTORY_ENV} is not configured.");
				return;
			}

			using var directory = new TemporaryDirectory();

			string guiDirectory = Path.Combine(directory.Path, "Gui");

			copyGuiFiles(sourceDirectory, guiDirectory);

			string guiPath = Path.Combine(guiDirectory, "Gui.exe");

			Assert.IsTrue(File.Exists(guiPath));

			string scenarioPath = Path.Combine(
				directory.Path,
				$"Cleanup_{mode}_{Guid.NewGuid():N}.scenario");

			bool fail = mode == "Fail";
			bool stop = mode == "Stop";
			bool timeout = mode == "Timeout";

			var steps = new List<ScenarioStep>
			{
				new ScenarioStep(
					1,
					ScenarioCommandType.LAUNCH_GUI,
					Array.Empty<string>(),
					"LAUNCH GUI")
			};

			if (fail || stop)
			{
				steps.Add(
					new ScenarioStep(
						2,
						ScenarioCommandType.LAUNCH_GUI,
						Array.Empty<string>(),
						"LAUNCH GUI"));
			}

			if (timeout)
			{
				steps.Add(
					new ScenarioStep(
						2,
						ScenarioCommandType.WAIT_SHIKIGAMI_AUTO_REPAIR,
						Array.Empty<string>(),
						"WAIT SHIKIGAMI AUTO REPAIR"));
			}

			var scenario = new Scenario(scenarioPath, 1, steps.Count, steps);

			using var logger = new ScenarioLogger(Path.Combine(directory.Path, "Log"));

			var executor = new ScenarioExecutor(
				logger,
				guiPath,
				new WindowBounds(0, 0, 800, 600));

			var commandExecutor = new ScenarioCommandExecutor(logger);

			var options = new ScenarioExecutionOptions(
				watchMode: false,
				cleanupGuiOnExit: cleanupGuiOnExit,
				arrangeGuiWindow: false);

			var clock = new FakeTimeSource();

			var scheduler = new FakeWaitScheduler(clock);

			var logs = new List<string>();

			var executedLines = new List<int>();

			Process? process = null;
			GuiSession? session = null;
			ScenarioExecutionContext? capturedContext = null;
			TimeBudget? budget = null;

			bool launchCompleted = false;
			bool runningAtResultLog = false;
			bool sessionPresentAtResultLog = false;

			int resultLogCount = 0;

			logger.LogWritten += line =>
			{
				logs.Add(line);

				if (line.Contains("Scenario Result:"))
				{
					resultLogCount++;

					runningAtResultLog = process != null && !process.HasExited;

					sessionPresentAtResultLog =
						session != null &&
						ReferenceEquals(
							session,
							capturedContext?.GuiSession);
				}
			};

			logger.StepPassedEvent += step =>
			{
				if (stop && step.LineNumber == 1)
				{
					executor.Stop();
				}
			};

			logger.ScenarioValidationStarted(scenarioPath);
			logger.ScenarioLoaded(scenario);

			try
			{
				ScenarioExecutionResult result = executor.Execute(
					scenario,
					options,
					(step, context) =>
					{
						capturedContext = context;
						executedLines.Add(step.LineNumber);

						if (step.LineNumber == 1)
						{
							process = Process.Start(
								new ProcessStartInfo
								{
									FileName = guiPath,
									WorkingDirectory = guiDirectory,
									UseShellExecute = false
								})
								?? throw new InvalidOperationException("Could not start test GUI.");

							var application = FlaUI.Core.Application.Attach(process.Id);

							session = new GuiSession(application, new UIA2Automation());

							context.GuiSession = session;

							var guiOperator = new GuiOperator();

							session.MainWindow =
								new ProcessWindowWaiter().WaitForProcessWindow(
									session,
									element => element.Properties.AutomationId.ValueOrDefault ==
										AutomationIds.MainForm.ID,
									30000,
									100);

							session.MainElementMap = guiOperator.GetMainElementMap(session);

							session.LastCheckedDialogButtons = Array.Empty<AutomationElement>();

							launchCompleted = true;

							return;
						}

						if (timeout)
						{
							scheduler.SleepAction = milliseconds =>
							{
								if (scheduler.SleepRequests.Count == 1)
								{
									executor.Stop();
								}

								clock.AdvanceTicks(milliseconds * 10L);
							};

							budget = TimeBudget.Start(5000, clock);

							new ShikigamiDataWaiter().WaitForAutoRepair(
								context,
								budget,
								new PollingWaiter(clock, scheduler));

							return;
						}

						// 既存Sessionに対して再度LAUNCH GUIを実行する。
						commandExecutor.Execute(step, context);
					});

				if (!launchCompleted)
				{
					Console.WriteLine($"ErrorMessage={result.ErrorMessage}");
					Console.WriteLine(string.Join(Environment.NewLine, logs));
				}

				Assert.IsTrue(launchCompleted, result.ErrorMessage);
				Assert.IsNotNull(process);
				Assert.IsNotNull(session);
				Assert.IsNotNull(capturedContext);

				int processId = process!.Id;

				bool expectedFailure = fail || timeout;

				Assert.AreEqual(!expectedFailure && !stop, result.IsSuccess);
				Assert.AreEqual(stop, result.IsStopped);
				Assert.AreEqual(1, result.PassedCount);
				Assert.AreEqual(expectedFailure ? 1 : 0, result.FailedCount);
				Assert.AreEqual(expectedFailure ? 2 : -1, result.FailedLineNumber);

				CollectionAssert.AreEqual(
					expectedFailure ? new[] { 1, 2 } : new[] { 1 },
					executedLines.ToArray());

				if (fail)
				{
					Assert.AreEqual(
						"Gui.exe is already running.",
						result.ErrorMessage);
				}
				else if (timeout)
				{
					Assert.AreEqual(
						"Shikigami auto repair was not completed within the timeout.",
						result.ErrorMessage);

					Assert.IsNotNull(budget);
					Assert.IsTrue(budget!.IsExpired);

					Assert.AreEqual(50000L, clock.Timestamp);

					CollectionAssert.AreEqual(
						Enumerable.Repeat(100, 50).ToArray(),
						scheduler.SleepRequests.ToArray());
				}
				else
				{
					Assert.IsNull(result.ErrorMessage);
				}

				if (stop || timeout)
				{
					Assert.IsTrue(
						capturedContext!.CancellationToken.IsCancellationRequested);
				}

				Assert.AreEqual(1, resultLogCount);
				Assert.IsTrue(runningAtResultLog);
				Assert.IsTrue(sessionPresentAtResultLog);

				string expectedResult =
					expectedFailure ? "FAIL" :
					stop ? "STOPPED" : "PASS";

				Assert.IsTrue(
					logs.Any(line => line.EndsWith(
						$"Scenario Result: {expectedResult}",
						StringComparison.Ordinal)));

				if (expectedFailure)
				{
					int captureLogIndex = logs.FindIndex(
						line => line.Contains("Screenshot:") ||
							line.Contains("Screenshot capture failed:"));

					int resultLogIndex = logs.FindIndex(
						line => line.Contains("Scenario Result: FAIL"));

					Assert.IsTrue(captureLogIndex >= 0);
					Assert.IsTrue(captureLogIndex < resultLogIndex);
				}

				process.Refresh();

				if (cleanupGuiOnExit)
				{
					Assert.IsTrue(process.HasExited);
					Assert.IsNull(capturedContext!.GuiSession);
					Assert.IsNull(session!.MainWindow);
					Assert.IsNull(session.MainElementMap);
					Assert.IsNull(session.LastCheckedDialogButtons);
				}
				else
				{
					Assert.IsFalse(process.HasExited);
					Assert.AreSame(session, capturedContext!.GuiSession);
					Assert.IsNotNull(session!.MainWindow);
					Assert.IsNotNull(session.MainElementMap);
					Assert.IsNotNull(session.LastCheckedDialogButtons);
				}

				Console.WriteLine(
					$"Mode={mode} " +
					$"Cleanup={cleanupGuiOnExit} " +
					$"PID={processId} " +
					$"Result={expectedResult} " +
					$"RunningAtResult={runningAtResultLog} " +
					$"HasExited={process.HasExited} " +
					$"SessionReleased={capturedContext!.GuiSession == null}");
			}
			finally
			{
				try
				{
					// テスト自身が起動したプロセスだけを終了する。
					if (process != null)
					{
						if (!process.HasExited)
						{
							process.Kill();
						}

						if (!process.WaitForExit(5000))
						{
							throw new InvalidOperationException("Test GUI did not exit.");
						}
					}
				}
				finally
				{
					try
					{
						if (session != null &&
							ReferenceEquals(
								session,
								capturedContext?.GuiSession))
						{
							capturedContext!.GuiSession = null;
							session.Dispose();
						}
					}
					finally
					{
						process?.Dispose();
					}
				}
			}
		}

		[TestMethod]
		public void Execute_CleanupWithoutSessionReturnsNormally()
		{
			using var directory = new TemporaryDirectory();

			string scenarioPath = Path.Combine(directory.Path, "CleanupWithoutSession.scenario");

			var step = new ScenarioStep(
				1,
				ScenarioCommandType.BREAK_SHIKIGAMI_HEADER,
				Array.Empty<string>(),
				"BREAK SHIKIGAMI HEADER");

			var scenario = new Scenario(
				scenarioPath,
				1,
				1,
				new[] { step });

			using var logger = new ScenarioLogger(
				Path.Combine(directory.Path, "Log"));

			var executor = new ScenarioExecutor(
				logger,
				Path.Combine(directory.Path, "Gui.exe"),
				new WindowBounds(0, 0, 800, 600));

			var options = new ScenarioExecutionOptions(
				watchMode: false,
				cleanupGuiOnExit: true,
				arrangeGuiWindow: false);

			ScenarioExecutionContext? capturedContext = null;

			logger.ScenarioValidationStarted(scenarioPath);
			logger.ScenarioLoaded(scenario);

			ScenarioExecutionResult result = executor.Execute(
				scenario,
				options,
				(_, context) =>
				{
					capturedContext = context;
				});

			Assert.IsTrue(result.IsSuccess);
			Assert.IsFalse(result.IsStopped);
			Assert.AreEqual(1, result.PassedCount);
			Assert.AreEqual(0, result.FailedCount);
			Assert.IsNotNull(capturedContext);
			Assert.IsNull(capturedContext!.GuiSession);
		}

		private static void copyGuiFiles(string sourceDirectory, string destinationDirectory)
		{
			Directory.CreateDirectory(destinationDirectory);

			foreach (string file in Directory.GetFiles(sourceDirectory))
			{
				File.Copy(
					file,
					Path.Combine(
						destinationDirectory,
						Path.GetFileName(file)));
			}

			string dataDirectory = Path.Combine(destinationDirectory, "Data");

			Directory.CreateDirectory(dataDirectory);

			foreach (string fileName in new[]
			{
				"ShikigamiData.csv",
				"AppVersion.txt"
			})
			{
				File.Copy(
					Path.Combine(sourceDirectory, "Data", fileName),
					Path.Combine(dataDirectory, fileName));
			}
		}
	}
}
