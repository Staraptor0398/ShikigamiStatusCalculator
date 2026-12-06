using ScenarioRunner.Log;
using ScenarioRunnerTest.TestUtil;
using System.Text.RegularExpressions;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class ScenarioLogger_Test
	{
		[TestMethod]
		public void ScenarioValidationStarted_BatchOverloadWritesIdentityToDistinctLogs()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			var logger = new ScenarioLogger(temporaryDirectory.Path);

			logger.ScenarioValidationStarted(@"C:\ScenarioRoot\First\same.scenario", "First/same.scenario", 1);
			logger.ScenarioValidationStarted(@"C:\ScenarioRoot\Second\same.scenario", "Second/same.scenario", 2);
			logger.Dispose();

			string[] logPaths = Directory.GetFiles(temporaryDirectory.Path, "*.log");
			Assert.HasCount(2, logPaths);
			Assert.IsTrue(logPaths.All(path =>
				Regex.IsMatch(
					System.IO.Path.GetFileName(path),
					@"^ScenarioRunner_\d{8}_\d{6}_same(?:_\d+)?\.log$")));

			string firstLog = File.ReadAllText(logPaths.Single(path =>
				File.ReadAllText(path).Contains("Scenario Relative Path: First/same.scenario")));
			string secondLog = File.ReadAllText(logPaths.Single(path =>
				File.ReadAllText(path).Contains("Scenario Relative Path: Second/same.scenario")));

			AssertTimestampedLine(firstLog, "Scenario: same.scenario");
			AssertTimestampedLine(firstLog, "Scenario Relative Path: First/same.scenario");
			AssertTimestampedLine(firstLog, "Scenario Sequence: 1");
			AssertTimestampedLine(secondLog, "Scenario: same.scenario");
			AssertTimestampedLine(secondLog, "Scenario Relative Path: Second/same.scenario");
			AssertTimestampedLine(secondLog, "Scenario Sequence: 2");
		}

		[TestMethod]
		public void ScenarioValidationStarted_LegacyOverloadDoesNotWriteBatchIdentity()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			using (var logger = new ScenarioLogger(temporaryDirectory.Path))
			{
				logger.ScenarioValidationStarted(@"C:\ScenarioRoot\legacy.scenario");
			}

			string logPath = Directory.GetFiles(temporaryDirectory.Path, "*.log").Single();
			string log = File.ReadAllText(logPath);

			Assert.IsTrue(log.Split(new[] { Environment.NewLine }, StringSplitOptions.None)
				.Any(line => Regex.IsMatch(line, TimestampedLinePattern("Scenario: legacy.scenario"))));
			Assert.DoesNotContain(log, "Scenario Relative Path:");
			Assert.DoesNotContain(log, "Scenario Sequence:");
			Assert.IsTrue(Regex.IsMatch(
				System.IO.Path.GetFileName(logPath),
				@"^ScenarioRunner_\d{8}_\d{6}_legacy\.log$"));
		}

		[TestMethod]
		public void ScenarioValidationFailed_PreservesBatchIdentity()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			using (var logger = new ScenarioLogger(temporaryDirectory.Path))
			{
				logger.ScenarioValidationStarted(@"C:\ScenarioRoot\invalid.scenario", "01/invalid.scenario", 7);
				logger.ScenarioValidationFailed("Invalid Scenario syntax.");
			}

			string log = File.ReadAllText(Directory.GetFiles(temporaryDirectory.Path, "*.log").Single());

			AssertTimestampedLine(log, "Scenario Relative Path: 01/invalid.scenario");
			AssertTimestampedLine(log, "Scenario Sequence: 7");
			AssertTimestampedLine(log, "Scenario Result: VALIDATION FAILED");
		}

		[TestMethod]
		[DataRow(null, 1)]
		[DataRow("", 1)]
		[DataRow(" ", 1)]
		[DataRow(@"C:\absolute.scenario", 1)]
		[DataRow(@"01\scenario.scenario", 1)]
		[DataRow("01//scenario.scenario", 1)]
		[DataRow("./scenario.scenario", 1)]
		[DataRow("01/../scenario.scenario", 1)]
		[DataRow("01/scenario.scenario", 0)]
		[DataRow("01/scenario.scenario", -1)]
		public void ScenarioValidationStarted_BatchOverloadRejectsInvalidArgumentsWithoutCreatingLog(
			string? relativePath,
			int sequence)
		{
			using var temporaryDirectory = new TemporaryDirectory();
			using var logger = new ScenarioLogger(temporaryDirectory.Path);

			Assert.ThrowsExactly<ArgumentException>(() =>
				logger.ScenarioValidationStarted(@"C:\ScenarioRoot\scenario.scenario", relativePath!, sequence));

			Assert.IsEmpty(Directory.GetFiles(temporaryDirectory.Path));
		}

		private static void AssertTimestampedLine(string log, string message)
		{
			Assert.IsTrue(log.Split(new[] { Environment.NewLine }, StringSplitOptions.None)
				.Any(line => Regex.IsMatch(line, TimestampedLinePattern(message))));
		}

		private static string TimestampedLinePattern(string message)
		{
			return @"^\[\d{2}:\d{2}:\d{2}\.\d{3}\] " + Regex.Escape(message) + "$";
		}
	}
}
