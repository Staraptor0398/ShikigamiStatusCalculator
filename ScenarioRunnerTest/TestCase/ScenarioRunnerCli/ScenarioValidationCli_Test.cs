using ScenarioRunnerCli;
using ScenarioRunnerTest.TestUtil;
using System.Diagnostics;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class ScenarioValidationCli_Test
	{
		[TestMethod]
		public void Validate_ValidScenarioReturnsSuccessWithoutExecutionArtifacts()
		{
			using var fixture = new CliFixture();
			string scenarioPath = fixture.WriteFile(@"Scenario Files\Valid.scenario", "START\nOPEN GUI\nLOAD MITAMA \"Missing.mitama.json\"\nCLOSE GUI\nEND\n");
			string originalContents = File.ReadAllText(scenarioPath);

			CliResult actual = fixture.Run("--validate", @"""Scenario Files\Valid.scenario""");

			Assert.AreEqual(0, actual.ExitCode, actual.StandardError);
			CollectionAssert.AreEqual(
				new[] { "Scenario Validation", $"File: {scenarioPath}", "Validation Result: PASS" },
				getLines(actual.StandardOutput));
			Assert.AreEqual(string.Empty, actual.StandardError);
			Assert.AreEqual(originalContents, File.ReadAllText(scenarioPath));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
			Assert.IsFalse(File.Exists(System.IO.Path.Combine(fixture.WorkDirectory, "Gui.exe")));
		}

		[TestMethod]
		public void Validate_SyntaxErrorReportsOriginalLineAndReturnsFailure()
		{
			using var fixture = new CliFixture();
			string scenarioPath = fixture.WriteFile("Invalid.scenario", "# Comment\n\nSTART\nCALCULATE\nEND\n");

			CliResult actual = fixture.Run("--validate", "Invalid.scenario");

			Assert.AreEqual(1, actual.ExitCode);
			CollectionAssert.AreEqual(
				new[] { "Scenario Validation", $"File: {scenarioPath}", "Validation Result: FAIL" },
				getLines(actual.StandardOutput));
			CollectionAssert.AreEqual(
				new[] { $"Error: {scenarioPath}", "Unknown command at line 4: CALCULATE" },
				getLines(actual.StandardError));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void Validate_StaticValidationErrorDoesNotInventLineNumber()
		{
			using var fixture = new CliFixture();
			string scenarioPath = fixture.WriteFile("MissingEnd.scenario", "START\nOPEN GUI\n");

			CliResult actual = fixture.Run("--validate", "MissingEnd.scenario");

			Assert.AreEqual(1, actual.ExitCode);
			CollectionAssert.AreEqual(
				new[] { "Scenario Validation", $"File: {scenarioPath}", "Validation Result: FAIL" },
				getLines(actual.StandardOutput));
			CollectionAssert.AreEqual(
				new[] { $"Error: {scenarioPath}", "END is not defined." },
				getLines(actual.StandardError));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void Validate_MissingFileReturnsFailure()
		{
			using var fixture = new CliFixture();
			string missingPath = System.IO.Path.Combine(fixture.WorkDirectory, "Missing.scenario");

			CliResult actual = fixture.Run("--validate", "Missing.scenario");

			Assert.AreEqual(1, actual.ExitCode);
			CollectionAssert.AreEqual(
				new[] { "Scenario Validation", $"File: {missingPath}", "Validation Result: FAIL" },
				getLines(actual.StandardOutput));
			CollectionAssert.AreEqual(
				new[] { $"Error: {missingPath}", "Scenario file was not found." },
				getLines(actual.StandardError));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void Validate_InvalidPathReturnsValidationFailureRatherThanArgumentFailure()
		{
			using var fixture = new CliFixture();

			CliResult actual = fixture.Run("--validate", "\"Invalid|Path.scenario\"");

			Assert.AreEqual(1, actual.ExitCode);
			CollectionAssert.Contains(getLines(actual.StandardOutput), "Validation Result: FAIL");
			CollectionAssert.Contains(getLines(actual.StandardError), "Error: Invalid|Path.scenario");
			Assert.IsFalse(actual.StandardOutput.Contains("Usage:"));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void ValidateDirectory_AllValidScenariosReturnSuccessInDiscoveryOrder()
		{
			using var fixture = new CliFixture();
			fixture.WriteFile(@"Scenarios\ZDir\Same.scenario", "START\nCLOSE GUI\nEND\n");
			fixture.WriteFile(@"Scenarios\aDir\Nested\Same.scenario", "START\nOPEN GUI\nEND\n");
			fixture.WriteFile(@"Scenarios\Ignored.txt", "INVALID CONTENT");

			CliResult actual = fixture.Run("--validate-directory", "Scenarios");

			Assert.AreEqual(0, actual.ExitCode, actual.StandardError);
			Assert.AreEqual(string.Empty, actual.StandardError);
			CollectionAssert.AreEqual(
				new[] { @"[Validation] PASS: aDir\Nested\Same.scenario", @"[Validation] PASS: ZDir\Same.scenario" },
				getValidationLines(actual.StandardOutput));
			assertSummary(actual.StandardOutput, 2, 2, 0, true);
			Assert.IsFalse(actual.StandardOutput.Contains("Failed Scenarios:"));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void ValidateDirectory_ContinuesAfterErrorsAndPreservesExistingArtifacts()
		{
			using var fixture = new CliFixture();
			string firstPath = fixture.WriteFile(@"Scenarios\01_Syntax.scenario", "START\nCALCULATE\nEND\n");
			string secondPath = fixture.WriteFile(@"Scenarios\02_Validation.scenario", "START\nSEL SET EFFECT MODE 3\nEND\n");
			string thirdPath = fixture.WriteFile(@"Scenarios\03_Locked.scenario", "START\nEND\n");
			string fourthPath = fixture.WriteFile(@"Scenarios\04_Valid.scenario", "START\nBREAK SHIKIGAMI HEADER\nEND\n");
			string[] protectedPaths =
			{
				fixture.WriteFile(@"Log\ScenarioBatchPlan.json", "existing plan"),
				fixture.WriteFile(@"Log\ScenarioBatchPlan.json.tmp", "existing temporary plan"),
				fixture.WriteFile(@"Log\ScenarioBatchMetadata.json", "existing metadata"),
				fixture.WriteFile(@"Log\ScenarioRunner_20260101_000000_existing.log", "existing log"),
				fixture.WriteFile(@"Data\ShikigamiData.csv", "existing data"),
				fixture.WriteFile(@"Scenarios\fixture.mitama.json", "existing fixture"),
				firstPath, secondPath, thirdPath, fourthPath
			};
			byte[][] originalBytes = protectedPaths.Select(File.ReadAllBytes).ToArray();
			string[] originalFiles = fixture.GetFiles();

			CliResult actual;

			using (var stream = new FileStream(thirdPath, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				actual = fixture.Run("--validate-directory", "Scenarios");
			}

			Assert.AreEqual(1, actual.ExitCode);
			CollectionAssert.AreEqual(
				new[]
				{
					"[Validation] FAIL: 01_Syntax.scenario",
					"[Validation] FAIL: 02_Validation.scenario",
					"[Validation] FAIL: 03_Locked.scenario",
					"[Validation] PASS: 04_Valid.scenario"
				},
				getValidationLines(actual.StandardOutput));
			assertSummary(actual.StandardOutput, 4, 1, 3, false);
			string[] outputLines = getLines(actual.StandardOutput);
			int failedListIndex = Array.IndexOf(outputLines, "Failed Scenarios:");
			Assert.IsTrue(failedListIndex >= 0);
			CollectionAssert.AreEqual(
				new[] { "  01_Syntax.scenario", "  02_Validation.scenario", "  03_Locked.scenario" },
				outputLines.Skip(failedListIndex + 1).Take(3).ToArray());
			string[] errorLines = getLines(actual.StandardError);
			CollectionAssert.AreEqual(
				new[] { $"Error: {firstPath}", $"Error: {secondPath}", $"Error: {thirdPath}" },
				errorLines.Where(line => line.StartsWith("Error: ", StringComparison.Ordinal)).ToArray());
			CollectionAssert.Contains(errorLines, "Unknown command at line 2: CALCULATE");
			CollectionAssert.Contains(errorLines, "Unknown set effect mode at line 2: SEL SET EFFECT MODE 3");
			int lockedErrorIndex = Array.IndexOf(errorLines, $"Error: {thirdPath}");
			Assert.IsTrue(lockedErrorIndex >= 0 && lockedErrorIndex + 1 < errorLines.Length);
			Assert.IsFalse(string.IsNullOrWhiteSpace(errorLines[lockedErrorIndex + 1]));
			CollectionAssert.AreEqual(originalFiles, fixture.GetFiles());

			for (int index = 0; index < protectedPaths.Length; index++)
			{
				CollectionAssert.AreEqual(originalBytes[index], File.ReadAllBytes(protectedPaths[index]), protectedPaths[index]);
			}
		}

		[TestMethod]
		public void ValidateDirectory_MissingAndEmptyDirectoriesReturnFailure()
		{
			using var fixture = new CliFixture();
			fixture.WriteFile(@"Empty\Ignored.txt", string.Empty);

			CliResult missing = fixture.Run("--validate-directory", "Missing");
			CliResult empty = fixture.Run("--validate-directory", "Empty");
			CliResult invalid = fixture.Run("--validate-directory", "\"Invalid|Directory\"");

			Assert.AreEqual(1, missing.ExitCode);
			StringAssert.Contains(missing.StandardError, "Scenario directory was not found:");
			Assert.AreEqual(1, empty.ExitCode);
			StringAssert.Contains(empty.StandardError, "No Scenario files were found.");
			Assert.AreEqual(1, invalid.ExitCode);
			Assert.IsFalse(string.IsNullOrWhiteSpace(invalid.StandardError));
			Assert.IsFalse(missing.StandardOutput.Contains("Usage:"));
			Assert.IsFalse(empty.StandardOutput.Contains("Usage:"));
			Assert.IsFalse(invalid.StandardOutput.Contains("Usage:"));
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void InvalidValidationArgumentsReturnArgumentFailure()
		{
			using var fixture = new CliFixture();

			foreach (string arguments in new[] { "--validate", "--validate --help", "--validate-directory Scenarios --gui-path Gui.exe" })
			{
				CliResult actual = fixture.Run(arguments);

				Assert.AreEqual(2, actual.ExitCode, arguments);
				StringAssert.Contains(actual.StandardOutput, "Usage:");
				Assert.IsFalse(string.IsNullOrWhiteSpace(actual.StandardError));
			}

			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		[TestMethod]
		public void CapabilitiesAndHelpPreserveExistingContract()
		{
			using var fixture = new CliFixture();

			CliResult capabilities = fixture.Run("--capabilities");
			CliResult help = fixture.Run("--help");

			Assert.AreEqual(0, capabilities.ExitCode, capabilities.StandardError);
			Assert.AreEqual("ScenarioBatchPlan=1" + Environment.NewLine, capabilities.StandardOutput);
			Assert.AreEqual(string.Empty, capabilities.StandardError);
			Assert.AreEqual(0, help.ExitCode, help.StandardError);
			Assert.AreEqual(string.Empty, help.StandardError);
			StringAssert.Contains(help.StandardOutput, "--run <scenario path>");
			StringAssert.Contains(help.StandardOutput, "--run-directory <directory path>");
			StringAssert.Contains(help.StandardOutput, "--validate <scenario path>");
			StringAssert.Contains(help.StandardOutput, "--validate-directory <directory path>");
			Assert.IsFalse(Directory.Exists(fixture.LogDirectory));
		}

		private static string[] getLines(string text)
		{
			return text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
		}

		private static string[] getValidationLines(string text)
		{
			return getLines(text).Where(line => line.StartsWith("[Validation] ", StringComparison.Ordinal)).ToArray();
		}

		private static void assertSummary(string output, int total, int passed, int failed, bool isSuccess)
		{
			string[] lines = getLines(output);
			CollectionAssert.Contains(lines, $"Total: {total}");
			CollectionAssert.Contains(lines, $"Validated: {total}");
			CollectionAssert.Contains(lines, $"Passed: {passed}");
			CollectionAssert.Contains(lines, $"Failed: {failed}");
			Assert.IsTrue(lines.Any(line => line.StartsWith("Elapsed: ", StringComparison.Ordinal)));
			Assert.AreEqual($"Validation Result: {(isSuccess ? "PASS" : "FAIL")}", lines.Last());
		}

		private sealed class CliFixture : IDisposable
		{
			private readonly TemporaryDirectory mTemporaryDirectory;
			private readonly string mCliPath;

			public string WorkDirectory => mTemporaryDirectory.Path;
			public string LogDirectory => System.IO.Path.Combine(WorkDirectory, "Log");

			public CliFixture()
			{
				mTemporaryDirectory = new TemporaryDirectory();

				try
				{
					string sourceCliPath = typeof(CommandLineOptions).Assembly.Location;
					string sourceDirectory = System.IO.Path.GetDirectoryName(sourceCliPath)!;
					mCliPath = System.IO.Path.Combine(WorkDirectory, "ScenarioRunnerCli.exe");

					foreach (string dependencyPath in Directory.GetFiles(sourceDirectory, "*.dll"))
					{
						File.Copy(dependencyPath, System.IO.Path.Combine(WorkDirectory, System.IO.Path.GetFileName(dependencyPath)));
					}

					File.Copy(sourceCliPath, mCliPath);

					if (File.Exists(sourceCliPath + ".config"))
					{
						File.Copy(sourceCliPath + ".config", mCliPath + ".config");
					}

					Assert.IsTrue(File.Exists(System.IO.Path.Combine(WorkDirectory, "ScenarioRunner.Engine.dll")));
				}
				catch
				{
					mTemporaryDirectory.Dispose();
					throw;
				}
			}

			public string WriteFile(string relativePath, string contents)
			{
				string filePath = System.IO.Path.Combine(WorkDirectory, relativePath);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(filePath)!);
				File.WriteAllText(filePath, contents);

				return filePath;
			}

			public string[] GetFiles()
			{
				string[] files = Directory.GetFiles(WorkDirectory, "*", SearchOption.AllDirectories);
				Array.Sort(files, StringComparer.Ordinal);

				return files;
			}

			public CliResult Run(params string[] arguments)
			{
				var startInfo = new ProcessStartInfo
				{
					FileName = mCliPath,
					Arguments = string.Join(" ", arguments),
					WorkingDirectory = WorkDirectory,
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					CreateNoWindow = true
				};

				using var process = new Process { StartInfo = startInfo };
				Assert.IsTrue(process.Start());
				var standardOutput = process.StandardOutput.ReadToEndAsync();
				var standardError = process.StandardError.ReadToEndAsync();

				if (!process.WaitForExit(30000))
				{
					process.Kill();
					process.WaitForExit();
					Assert.Fail($"ScenarioRunnerCli timed out: {startInfo.Arguments}");
				}

				return new CliResult(process.ExitCode, standardOutput.GetAwaiter().GetResult(), standardError.GetAwaiter().GetResult());
			}

			public void Dispose()
			{
				mTemporaryDirectory.Dispose();
			}
		}

		private sealed class CliResult
		{
			public int ExitCode { get; }
			public string StandardOutput { get; }
			public string StandardError { get; }

			public CliResult(int exitCode, string standardOutput, string standardError)
			{
				ExitCode = exitCode;
				StandardOutput = standardOutput;
				StandardError = standardError;
			}
		}
	}
}
