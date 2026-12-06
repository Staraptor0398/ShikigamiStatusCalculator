using ScenarioRunnerCli;
using ScenarioRunnerTest.TestUtil;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class ScenarioCliRunner_Test
	{
		[TestMethod]
		public void Run_BatchOverloadRejectsInvalidPathOrSequenceBeforeResolvingGui()
		{
			var runner = new ScenarioCliRunner();
			string?[] invalidPaths =
			{
				null,
				string.Empty,
				" ",
				@"C:\absolute.scenario",
				@"01\scenario.scenario",
				"01//scenario.scenario",
				"./scenario.scenario",
				"01/../scenario.scenario"
			};

			foreach (string? relativePath in invalidPaths)
			{
				Assert.ThrowsExactly<ArgumentException>(() =>
					runner.Run("missing.scenario", "missing-gui.exe", false, relativePath!, 1));
			}

			Assert.ThrowsExactly<ArgumentException>(() =>
				runner.Run("missing.scenario", "missing-gui.exe", false, "01/scenario.scenario", 0));
			Assert.ThrowsExactly<ArgumentException>(() =>
				runner.Run("missing.scenario", "missing-gui.exe", false, "01/scenario.scenario", -1));
		}
	}
}
