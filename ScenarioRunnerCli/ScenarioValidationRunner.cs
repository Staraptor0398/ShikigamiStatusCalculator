using ScenarioRunner.ScenarioFormat;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;

namespace ScenarioRunnerCli
{
	internal class ScenarioValidationRunner
	{
		private readonly ScenarioLoader mScenarioLoader;

		public ScenarioValidationRunner()
		{
			mScenarioLoader = new ScenarioLoader();
		}

		public bool Validate(string scenarioPath)
		{
			Console.WriteLine("Scenario Validation");

			string resolvedScenarioPath;

			try
			{
				resolvedScenarioPath = Path.GetFullPath(scenarioPath);
			}
			catch (Exception ex) when (
				ex is ArgumentException ||
				ex is NotSupportedException ||
				ex is IOException ||
				ex is UnauthorizedAccessException ||
				ex is SecurityException)
			{
				Console.WriteLine($"File: {scenarioPath}");
				writeError(scenarioPath, ex.Message);
				Console.WriteLine("Validation Result: FAIL");

				return false;
			}

			Console.WriteLine($"File: {resolvedScenarioPath}");

			bool isSuccess = validateScenario(resolvedScenarioPath);

			Console.WriteLine($"Validation Result: {(isSuccess ? "PASS" : "FAIL")}");

			return isSuccess;
		}

		public bool ValidateDirectory(string directoryPath)
		{
			string[] scenarioPaths = ScenarioFileFinder.Find(
				directoryPath, out string resolvedDirectoryPath);

			var stopwatch = Stopwatch.StartNew();

			int validatedCount = 0;
			int passedCount = 0;
			var failedScenarioPaths = new List<string>();

			Console.WriteLine("========================================");
			Console.WriteLine("Scenario Directory Validation");
			Console.WriteLine("========================================");
			Console.WriteLine($"Directory: {resolvedDirectoryPath}");
			Console.WriteLine($"Scenarios: {scenarioPaths.Length}");
			Console.WriteLine();

			foreach (string scenarioPath in scenarioPaths)
			{
				string relativeScenarioPath = scenarioPath
					.Substring(resolvedDirectoryPath.Length)
					.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

				validatedCount++;

				if (validateScenario(scenarioPath))
				{
					passedCount++;
					Console.WriteLine($"[Validation] PASS: {relativeScenarioPath}");
					continue;
				}

				failedScenarioPaths.Add(relativeScenarioPath);
				Console.WriteLine($"[Validation] FAIL: {relativeScenarioPath}");
			}

			stopwatch.Stop();

			int failedCount = failedScenarioPaths.Count;
			bool isSuccess = failedCount == 0;

			Console.WriteLine();
			Console.WriteLine("========================================");
			Console.WriteLine("Scenario Directory Validation Result");
			Console.WriteLine("========================================");
			Console.WriteLine($"Total: {scenarioPaths.Length}");
			Console.WriteLine($"Validated: {validatedCount}");
			Console.WriteLine($"Passed: {passedCount}");
			Console.WriteLine($"Failed: {failedCount}");

			if (failedCount > 0)
			{
				Console.WriteLine();
				Console.WriteLine("Failed Scenarios:");

				foreach (string failedScenarioPath in failedScenarioPaths)
				{
					Console.WriteLine($"  {failedScenarioPath}");
				}
			}

			Console.WriteLine();
			Console.WriteLine($"Elapsed: {stopwatch.Elapsed.TotalSeconds:F2} sec");
			Console.WriteLine($"Validation Result: {(isSuccess ? "PASS" : "FAIL")}");

			return isSuccess;
		}

		private bool validateScenario(string scenarioPath)
		{
			try
			{
				mScenarioLoader.Load(scenarioPath);

				return true;
			}
			catch (Exception ex) when (
				ex is FormatException ||
				ex is ScenarioValidationException ||
				ex is IOException ||
				ex is UnauthorizedAccessException ||
				ex is SecurityException ||
				ex is NotSupportedException)
			{
				writeError(scenarioPath, ex.Message);

				return false;
			}
		}

		private static void writeError(string scenarioPath, string message)
		{
			Console.Error.WriteLine($"Error: {scenarioPath}");
			Console.Error.WriteLine(message);
		}
	}
}
