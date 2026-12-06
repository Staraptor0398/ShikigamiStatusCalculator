using ScenarioRunnerCli;
using ScenarioRunnerTest.TestUtil;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class CommandLineOptions_Test
	{
		[TestMethod]
		public void Parse_CapabilitiesAloneSetsOnlyCapabilities()
		{
			CommandLineOptions actual = CommandLineOptions.Parse(new[] { "--capabilities" });

			Assert.IsTrue(actual.ShowCapabilities);
			Assert.IsFalse(actual.ShowHelp);
			Assert.IsFalse(actual.ValidateOnly);
			Assert.IsNull(actual.ScenarioPath);
			Assert.IsNull(actual.ScenarioDirectoryPath);
			Assert.IsNull(actual.GuiExecutablePath);
		}

		[TestMethod]
		public void Parse_CapabilitiesRejectsCombinedOptions()
		{
			string[][] invalidArguments =
			{
				new[] { "--capabilities", "--run", "scenario.scenario" },
				new[] { "--capabilities", "--run-directory", "scenarios" },
				new[] { "--capabilities", "--gui-path", "Gui.exe" },
				new[] { "--capabilities", "--help" },
				new[] { "--capabilities", "-h" },
				new[] { "--capabilities", "--capabilities" }
			};

			foreach (string[] arguments in invalidArguments)
			{
				Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(arguments));
			}
		}

		[TestMethod]
		public void Parse_RunAndRunDirectoryOptionsPreserveValues()
		{
			CommandLineOptions runOptions = CommandLineOptions.Parse(new[] { "--run", "scenario.scenario", "--gui-path", "Gui.exe" });
			CommandLineOptions directoryOptions = CommandLineOptions.Parse(new[] { "--run-directory", "scenarios", "--gui-path", "Gui.exe" });

			Assert.AreEqual("scenario.scenario", runOptions.ScenarioPath);
			Assert.AreEqual("Gui.exe", runOptions.GuiExecutablePath);
			Assert.IsFalse(runOptions.ShowCapabilities);
			Assert.IsFalse(runOptions.ValidateOnly);
			Assert.AreEqual("scenarios", directoryOptions.ScenarioDirectoryPath);
			Assert.AreEqual("Gui.exe", directoryOptions.GuiExecutablePath);
			Assert.IsFalse(directoryOptions.ShowCapabilities);
			Assert.IsFalse(directoryOptions.ValidateOnly);
		}

		[TestMethod]
		public void Parse_HelpOptionsRemainValid()
		{
			CommandLineOptions longHelp = CommandLineOptions.Parse(new[] { "--help" });
			CommandLineOptions shortHelp = CommandLineOptions.Parse(new[] { "-h" });

			Assert.IsTrue(longHelp.ShowHelp);
			Assert.IsFalse(longHelp.ShowCapabilities);
			Assert.IsFalse(longHelp.ValidateOnly);
			Assert.IsTrue(shortHelp.ShowHelp);
			Assert.IsFalse(shortHelp.ValidateOnly);
		}

		[TestMethod]
		public void Parse_RejectsInvalidExistingArgumentForms()
		{
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(Array.Empty<string>()));
			Assert.ThrowsExactly<ArgumentNullException>(() => CommandLineOptions.Parse(null!));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--unknown" }));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--run" }));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--run-directory" }));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--gui-path" }));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--run", "scenario.scenario", "--run-directory", "scenarios" }));
			Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { "--gui-path", "Gui.exe" }));
		}

		[TestMethod]
		public void Parse_ValidateSetsOnlyScenarioPathAndValidationMode()
		{
			CommandLineOptions actual = CommandLineOptions.Parse(new[] { "--validate", @".\Scenario Files\Valid.scenario" });

			Assert.AreEqual(@".\Scenario Files\Valid.scenario", actual.ScenarioPath);
			Assert.IsNull(actual.ScenarioDirectoryPath);
			Assert.IsNull(actual.GuiExecutablePath);
			Assert.IsFalse(actual.ShowHelp);
			Assert.IsFalse(actual.ShowCapabilities);
			Assert.IsTrue(actual.ValidateOnly);
		}

		[TestMethod]
		public void Parse_ValidateDirectorySetsOnlyDirectoryPathAndValidationMode()
		{
			CommandLineOptions actual = CommandLineOptions.Parse(new[] { "--validate-directory", @"C:\Scenario Files" });

			Assert.IsNull(actual.ScenarioPath);
			Assert.AreEqual(@"C:\Scenario Files", actual.ScenarioDirectoryPath);
			Assert.IsNull(actual.GuiExecutablePath);
			Assert.IsFalse(actual.ShowHelp);
			Assert.IsFalse(actual.ShowCapabilities);
			Assert.IsTrue(actual.ValidateOnly);
		}

		[TestMethod]
		public void Parse_ValidationRejectsMissingOrInvalidPathArguments()
		{
			foreach (string option in new[] { "--validate", "--validate-directory" })
			{
				Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { option }));

				string[] invalidPaths =
				{
					null!, string.Empty, " ", "\t", "--run", "--run-directory", "--gui-path",
					"--validate", "--validate-directory", "--capabilities", "--help", "-h", "--unknown"
				};

				foreach (string path in invalidPaths)
				{
					Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(new[] { option, path }));
				}

				CommandLineOptions actual = CommandLineOptions.Parse(new[] { option, @".\-Example" });
				Assert.IsTrue(actual.ValidateOnly);
				Assert.AreEqual(@".\-Example", actual.ScenarioPath ?? actual.ScenarioDirectoryPath);
			}
		}

		[TestMethod]
		public void Parse_ValidationRejectsCombinedAndDuplicateOptions()
		{
			string[][] otherArguments =
			{
				new[] { "--run", "scenario.scenario" },
				new[] { "--run-directory", "scenarios" },
				new[] { "--gui-path", "Gui.exe" },
				new[] { "--validate", "other.scenario" },
				new[] { "--validate-directory", "other" },
				new[] { "--capabilities" },
				new[] { "--help" },
				new[] { "-h" },
				new[] { "--unknown" },
				new[] { "extra" }
			};

			foreach (string option in new[] { "--validate", "--validate-directory" })
			{
				string[] validationArguments = { option, "target" };

				foreach (string[] arguments in otherArguments)
				{
					Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(validationArguments.Concat(arguments).ToArray()));
					Assert.ThrowsExactly<ArgumentException>(() => CommandLineOptions.Parse(arguments.Concat(validationArguments).ToArray()));
				}
			}
		}
	}
}
