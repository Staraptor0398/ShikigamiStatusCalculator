using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace ScenarioRunnerCli
{
	public class ScenarioBatchRunner
	{
		public bool Run(string directoryPath, string guiExecutablePath)
		{
			if (string.IsNullOrWhiteSpace(directoryPath))
			{
				throw new ArgumentException("Scenario directory path is empty.", nameof(directoryPath));
			}

			string logDirectoryPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
			ScenarioBatchPlanWriter.PrepareLogDirectory(logDirectoryPath);

			string resolvedDirectoryPath = Path.GetFullPath(directoryPath);

			if (!Directory.Exists(resolvedDirectoryPath))
			{
				throw new DirectoryNotFoundException($"Scenario directory was not found: {resolvedDirectoryPath}");
			}

			string[] scenarioPaths = Directory.GetFiles(resolvedDirectoryPath, "*.scenario", SearchOption.AllDirectories);
			Array.Sort(scenarioPaths, StringComparer.OrdinalIgnoreCase);

			if (scenarioPaths.Length == 0)
			{
				throw new InvalidOperationException("No Scenario files were found.");
			}

			ScenarioBatchPlan plan = ScenarioBatchPlanWriter.Create(resolvedDirectoryPath, scenarioPaths);
			ScenarioBatchPlanWriter.Write(logDirectoryPath, plan);

			var stopwatch = Stopwatch.StartNew();
			var runner = new ScenarioCliRunner();
			var shikigamiDataRestorer = new ShikigamiDataRestorer();

			int executedCount = 0;
			int passedCount = 0;
			var failedScenarioPaths = new List<string>();

			bool aborted = false;

			Console.WriteLine("========================================");
			Console.WriteLine("Scenario Batch");
			Console.WriteLine("========================================");
			Console.WriteLine($"Directory: {resolvedDirectoryPath}");
			Console.WriteLine($"Scenarios: {plan.ExpectedScenarioCount}");

			for (int index = 0; index < scenarioPaths.Length; index++)
			{
				string scenarioPath = scenarioPaths[index];
				ScenarioBatchPlanScenario plannedScenario = plan.Scenarios[index];
				string relativeScenarioPath = plannedScenario.RelativePath;
				string displayedScenarioPath = relativeScenarioPath.Replace('/', Path.DirectorySeparatorChar);

				Console.WriteLine();
				Console.WriteLine($"[Batch] Running: {displayedScenarioPath}");

				executedCount++;

				if (runner.Run(
					scenarioPath,
					guiExecutablePath,
					true,
					relativeScenarioPath,
					plannedScenario.Sequence))
				{
					passedCount++;
					Console.WriteLine($"[Batch] PASS: {displayedScenarioPath}");
					continue;
				}

				failedScenarioPaths.Add(displayedScenarioPath);
				Console.WriteLine($"[Batch] FAIL: {displayedScenarioPath}");

				if (!shikigamiDataRestorer.Restore(guiExecutablePath))
				{
					Console.WriteLine("[Batch] Aborting remaining scenarios because ShikigamiData.csv could not be restored.");

					aborted = true;
					break;
				}
			}

			stopwatch.Stop();

			int failedCount = failedScenarioPaths.Count;
			bool isSuccess = failedCount == 0 && !aborted;

			Console.WriteLine();
			Console.WriteLine("========================================");
			Console.WriteLine("Scenario Batch Result");
			Console.WriteLine("========================================");
			Console.WriteLine($"Total: {plan.ExpectedScenarioCount}");
			Console.WriteLine($"Executed: {executedCount}");
			Console.WriteLine($"Passed: {passedCount}");
			Console.WriteLine($"Failed: {failedCount}");

			if (aborted)
			{
				Console.WriteLine($"Skipped: {plan.ExpectedScenarioCount - executedCount}");
			}

			if (failedScenarioPaths.Count > 0)
			{
				Console.WriteLine();
				Console.WriteLine("Failed Scenarios:");

				foreach (string failedScenarioPath in failedScenarioPaths)
				{
					Console.WriteLine($"  {failedScenarioPath}");
				}
			}

			Console.WriteLine($"Elapsed: {stopwatch.Elapsed.TotalSeconds:F2} sec");
			Console.WriteLine($"Batch Result: {(isSuccess ? "PASS" : "FAIL")}");

			return isSuccess;
		}
	}
}
