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
			Assert.AreEqual("scenarios", directoryOptions.ScenarioDirectoryPath);
			Assert.AreEqual("Gui.exe", directoryOptions.GuiExecutablePath);
			Assert.IsFalse(directoryOptions.ShowCapabilities);
		}

		[TestMethod]
		public void Parse_HelpOptionsRemainValid()
		{
			CommandLineOptions longHelp = CommandLineOptions.Parse(new[] { "--help" });
			CommandLineOptions shortHelp = CommandLineOptions.Parse(new[] { "-h" });

			Assert.IsTrue(longHelp.ShowHelp);
			Assert.IsFalse(longHelp.ShowCapabilities);
			Assert.IsTrue(shortHelp.ShowHelp);
			Assert.IsFalse(shortHelp.ShowCapabilities);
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
	}
}
