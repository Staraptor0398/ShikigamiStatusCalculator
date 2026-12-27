using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScenarioRunner.Automation.Model;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Execution;
using ScenarioRunner.Log;
using ScenarioRunner.ScenarioFormat;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil;
using ScenarioRunnerTest.TestUtil.Waiting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ScenarioRunnerTest.TestCase.Execution
{
	[TestClass]
	public class ScenarioExecutor_Test
	{
		[TestMethod]
		[DataRow(false, false)]
		[DataRow(false, true)]
		[DataRow(true, false)]
		[DataRow(true, true)]
		public void Execute_StopAtStepBoundary(bool stopAfterFirstStep, bool cleanupGuiOnExit)
		{
			using var directory = new TemporaryDirectory();

			string guiPath =
				Path.Combine(directory.Path, "Gui.exe");

			string scenarioPath =
				Path.Combine(directory.Path, "StopBoundary.scenario");

			string dataDirectory =
				Path.Combine(directory.Path, "Data");

			string dataPath =
				Path.Combine(dataDirectory, "ShikigamiData.csv");

			string logDirectory =
				Path.Combine(directory.Path, "Log");

			Directory.CreateDirectory(dataDirectory);

			string[] originalData =
			{
				"Rarity,Name",
				"SSR,Before",
				"SSR,Target"
			};

			File.WriteAllLines(dataPath, originalData);

			var firstStep = new ScenarioStep(
				1,
				ScenarioCommandType.BREAK_SHIKIGAMI_HEADER,
				Array.Empty<string>(),
				"BREAK SHIKIGAMI HEADER");

			var secondStep = new ScenarioStep(
				2,
				ScenarioCommandType.REMOVE_SHIKIGAMI,
				new[] { "Target" },
				"REMOVE SHIKIGAMI Target");

			var scenario = new Scenario(
				scenarioPath,
				1,
				2,
				new[] { firstStep, secondStep });

			using var logger =
				new ScenarioLogger(logDirectory);

			var executor = new ScenarioExecutor(
				logger,
				guiPath,
				new WindowBounds(0, 0, 800, 600));

			var logs = new List<string>();

			var startedLines = new List<int>();

			var passedLines = new List<int>();

			var failedLines = new List<int>();

			int stopRequests = 0;

			logger.LogWritten += line =>
			{
				logs.Add(line);

				// Execute開始後、最初のStepに入る直前。
				if (!stopAfterFirstStep &&
					line.EndsWith(
						"[Execution]",
						StringComparison.Ordinal))
				{
					stopRequests++;

					executor.Stop();
				}
			};

			logger.StepStartedEvent += step =>
			{
				startedLines.Add(step.LineNumber);
			};

			logger.StepPassedEvent += step =>
			{
				passedLines.Add(step.LineNumber);

				// 最初のStepが正常終了した直後。
				if (stopAfterFirstStep &&
					step.LineNumber == firstStep.LineNumber)
				{
					stopRequests++;

					executor.Stop();
				}
			};

			logger.StepFailedEvent += step =>
			{
				failedLines.Add(step.LineNumber);
			};

			logger.ScenarioValidationStarted(scenarioPath);

			logger.ScenarioLoaded(scenario);

			var options = new ScenarioExecutionOptions(
				watchMode: false,
				cleanupGuiOnExit: cleanupGuiOnExit,
				arrangeGuiWindow: false);

			ScenarioExecutionResult result =
				executor.Execute(scenario, options);

			Assert.AreEqual(1, stopRequests);

			Assert.IsFalse(result.IsSuccess);

			Assert.IsTrue(result.IsStopped);

			Assert.AreEqual(
				stopAfterFirstStep ? 1 : 0,
				result.PassedCount);

			Assert.AreEqual(0, result.FailedCount);

			Assert.AreEqual(-1, result.FailedLineNumber);

			Assert.IsNull(result.ErrorMessage);

			int[] expectedLines = stopAfterFirstStep
				? new[] { 1 }
				: Array.Empty<int>();

			CollectionAssert.AreEqual(
				expectedLines,
				startedLines.ToArray());

			CollectionAssert.AreEqual(
				expectedLines,
				passedLines.ToArray());

			Assert.AreEqual(0, failedLines.Count);

			CollectionAssert.AreEqual(
				stopAfterFirstStep
					? new[]
					{
						"BROKEN_HEADER",
						"SSR,Before",
						"SSR,Target"
					}
					: originalData,
				File.ReadAllLines(dataPath));

			Assert.AreEqual(
				1,
				logs.Count(line => line.EndsWith(
					"Scenario Result: STOPPED",
					StringComparison.Ordinal)));

			Assert.IsFalse(
				logs.Any(line => line.EndsWith(
					"Scenario Result: FAIL",
					StringComparison.Ordinal)));

			Assert.IsFalse(
				logs.Any(line => line.EndsWith(
					"Scenario Result: PASS",
					StringComparison.Ordinal)));
		}

		[TestMethod]
		[DataRow("SuccessThenStop")]
		[DataRow("Timeout")]
		[DataRow("Canceled")]
		[DataRow("FinalSuccess")]
		public void Execute_StopDuringWait_PreservesResultContract(string mode)
		{
			using var directory = new TemporaryDirectory();

			string guiPath =
				Path.Combine(directory.Path, "Gui.exe");

			string scenarioPath =
				Path.Combine(directory.Path, "StopDuringWait.scenario");

			string dataDirectory =
				Path.Combine(directory.Path, "Data");

			string dataPath =
				Path.Combine(dataDirectory, "ShikigamiData.csv");

			string repairMarkerPath =
				Path.Combine(directory.Path, "repair-marker.csv");

			string logDirectory =
				Path.Combine(directory.Path, "Log");

			Directory.CreateDirectory(dataDirectory);

			File.WriteAllLines(
				dataPath,
				new[]
				{
					"Rarity,Name",
					"SSR,Before",
					"SSR,Target"
				});

			bool timeout = mode == "Timeout";
			bool canceled = mode == "Canceled";
			bool finalSuccess = mode == "FinalSuccess";

			if (!timeout)
			{
				File.WriteAllText(
					repairMarkerPath,
					"Broken data evidence.");
			}

			var steps = new List<ScenarioStep>
			{
				new ScenarioStep(
					1,
					ScenarioCommandType.BREAK_SHIKIGAMI_HEADER,
					Array.Empty<string>(),
					"BREAK SHIKIGAMI HEADER"),

				new ScenarioStep(
					2,
					ScenarioCommandType.WAIT_SHIKIGAMI_AUTO_REPAIR,
					Array.Empty<string>(),
					"WAIT SHIKIGAMI AUTO REPAIR")
			};

			if (!finalSuccess)
			{
				steps.Add(
					new ScenarioStep(
						3,
						ScenarioCommandType.REMOVE_SHIKIGAMI,
						new[] { "Target" },
						"REMOVE SHIKIGAMI Target"));
			}

			var scenario = new Scenario(
				scenarioPath,
				1,
				steps.Count,
				steps);

			using var logger =
				new ScenarioLogger(logDirectory);

			var executor = new ScenarioExecutor(
				logger,
				guiPath,
				new WindowBounds(0, 0, 800, 600));

			var commandExecutor =
				new ScenarioCommandExecutor(logger);

			var clock = new FakeTimeSource();

			var scheduler = new FakeWaitScheduler(clock);

			var waiter = new PollingWaiter(
				clock,
				scheduler);

			var logs = new List<string>();

			var startedLines = new List<int>();

			var passedLines = new List<int>();

			var failedLines = new List<int>();

			var executedLines = new List<int>();

			int stopRequests = 0;

			bool cancellationObserved = false;

			logger.LogWritten += line =>
			{
				logs.Add(line);
			};

			logger.StepStartedEvent += step =>
			{
				startedLines.Add(step.LineNumber);
			};

			logger.StepPassedEvent += step =>
			{
				passedLines.Add(step.LineNumber);
			};

			logger.StepFailedEvent += step =>
			{
				failedLines.Add(step.LineNumber);
			};

			logger.ScenarioValidationStarted(scenarioPath);

			logger.ScenarioLoaded(scenario);

			var options = new ScenarioExecutionOptions(
				watchMode: false,
				cleanupGuiOnExit: true,
				arrangeGuiWindow: false);

			ScenarioExecutionResult result = executor.Execute(
				scenario,
				options,
				(step, context) =>
				{
					executedLines.Add(step.LineNumber);

					if (step.CommandType !=
						ScenarioCommandType.WAIT_SHIKIGAMI_AUTO_REPAIR)
					{
						commandExecutor.Execute(step, context);

						return;
					}

					context.ShikigamiBrokenDataFilePath =
						repairMarkerPath;

					scheduler.SleepAction = milliseconds =>
					{
						if (scheduler.SleepRequests.Count == 1)
						{
							// 実Waiterが最初の観測を完了し、
							// Sleepを要求した時点で例外またはStopを発行する。
							if (canceled)
							{
								throw new OperationCanceledException(
									"Injected cancellation during waiting.");
							}

							stopRequests++;

							executor.Stop();

							cancellationObserved =
								context.CancellationToken
									.IsCancellationRequested;
						}

						clock.AdvanceTicks(milliseconds * 10L);
					};

					new ShikigamiDataWaiter().WaitForAutoRepair(
						context,
						TimeBudget.Start(5000, clock),
						waiter);
				});

			// Stopは待機中の1回だけ。
			// CanceledはStopによらない直接的なOCE伝播を検証する。
			Assert.AreEqual(
				canceled ? 0 : 1,
				stopRequests);

			Assert.AreEqual(
				!canceled,
				cancellationObserved);

			CollectionAssert.AreEqual(
				new[] { 1, 2 },
				startedLines.ToArray());

			CollectionAssert.AreEqual(
				new[] { 1, 2 },
				executedLines.ToArray());

			if (timeout)
			{
				Assert.IsFalse(result.IsSuccess);

				Assert.IsFalse(result.IsStopped);

				Assert.AreEqual(1, result.PassedCount);

				Assert.AreEqual(1, result.FailedCount);

				Assert.AreEqual(2, result.FailedLineNumber);

				Assert.AreEqual(
					"Shikigami auto repair was not completed within the timeout.",
					result.ErrorMessage);

				CollectionAssert.AreEqual(
					new[] { 1 },
					passedLines.ToArray());

				CollectionAssert.AreEqual(
					new[] { 2 },
					failedLines.ToArray());

				Assert.AreEqual(
					50000L,
					clock.Timestamp);
			}
			else if (canceled)
			{
				Assert.IsFalse(result.IsSuccess);

				Assert.IsTrue(result.IsStopped);

				Assert.AreEqual(1, result.PassedCount);

				Assert.AreEqual(0, result.FailedCount);

				Assert.AreEqual(-1, result.FailedLineNumber);

				Assert.IsNull(result.ErrorMessage);

				CollectionAssert.AreEqual(
					new[] { 1 },
					passedLines.ToArray());

				Assert.AreEqual(0, failedLines.Count);

				Assert.AreEqual(0L, clock.Timestamp);
			}
			else
			{
				Assert.AreEqual(
					finalSuccess,
					result.IsSuccess);

				Assert.AreEqual(
					!finalSuccess,
					result.IsStopped);

				Assert.AreEqual(2, result.PassedCount);

				Assert.AreEqual(0, result.FailedCount);

				Assert.AreEqual(-1, result.FailedLineNumber);

				Assert.IsNull(result.ErrorMessage);

				CollectionAssert.AreEqual(
					new[] { 1, 2 },
					passedLines.ToArray());

				Assert.AreEqual(0, failedLines.Count);

				Assert.AreEqual(
					3000L,
					clock.Timestamp);
			}

			int expectedSleepCount =
				canceled ? 1 : timeout ? 50 : 3;

			CollectionAssert.AreEqual(
				Enumerable.Repeat(
					100,
					expectedSleepCount).ToArray(),
				scheduler.SleepRequests.ToArray());

			Assert.AreEqual(0, scheduler.YieldCount);

			// 後続StepによるTargetの削除が行われていないことを確認する。
			CollectionAssert.AreEqual(
				new[]
				{
					"BROKEN_HEADER",
					"SSR,Before",
					"SSR,Target"
				},
				File.ReadAllLines(dataPath));

			string expectedResult =
				timeout
					? "FAIL"
					: finalSuccess
						? "PASS"
						: "STOPPED";

			string[] resultLogs = logs
				.Where(line => line.Contains("Scenario Result:"))
				.ToArray();

			Assert.AreEqual(1, resultLogs.Length);

			StringAssert.EndsWith(
				resultLogs[0],
				$"Scenario Result: {expectedResult}");
		}
	}
}
