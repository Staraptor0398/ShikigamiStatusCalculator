using ScenarioRunnerCli;
using ScenarioRunnerTest.TestUtil;
using System.Text;
using System.Web.Script.Serialization;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class ScenarioBatchPlanWriter_Test
	{
		[TestMethod]
		public void Create_PreservesInputOrderAndRelativePaths()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string scenarioRoot = System.IO.Path.Combine(temporaryDirectory.Path, "ScenarioRoot");
			string[] scenarioPaths =
			{
				System.IO.Path.Combine(scenarioRoot, "zDir", "SameName.scenario"),
				System.IO.Path.Combine(scenarioRoot, "日本語", "SameName.scenario"),
				System.IO.Path.Combine(scenarioRoot, "ADir", "lowerCase.scenario")
			};

			ScenarioBatchPlan actual = ScenarioBatchPlanWriter.Create(scenarioRoot, scenarioPaths);

			Assert.AreEqual(1, actual.SchemaVersion);
			Assert.AreEqual(3, actual.ExpectedScenarioCount);
			Assert.HasCount(3, actual.Scenarios);
			Assert.AreEqual(1, actual.Scenarios[0].Sequence);
			Assert.AreEqual("zDir/SameName.scenario", actual.Scenarios[0].RelativePath);
			Assert.AreEqual(2, actual.Scenarios[1].Sequence);
			Assert.AreEqual("日本語/SameName.scenario", actual.Scenarios[1].RelativePath);
			Assert.AreEqual(3, actual.Scenarios[2].Sequence);
			Assert.AreEqual("ADir/lowerCase.scenario", actual.Scenarios[2].RelativePath);
		}

		[TestMethod]
		public void PrepareLogDirectory_RemovesOnlyPlanFilesAndCanBeRepeated()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string logDirectory = System.IO.Path.Combine(temporaryDirectory.Path, "Log");
			string planPath = System.IO.Path.Combine(logDirectory, "ScenarioBatchPlan.json");
			string temporaryPlanPath = planPath + ".tmp";
			string scenarioLogPath = System.IO.Path.Combine(logDirectory, "ScenarioRunner_20260101_010203_test.log");
			string unrelatedFilePath = System.IO.Path.Combine(logDirectory, "unrelated.txt");

			ScenarioBatchPlanWriter.PrepareLogDirectory(logDirectory);
			Assert.IsTrue(Directory.Exists(logDirectory));

			File.WriteAllText(planPath, "old plan");
			File.WriteAllText(temporaryPlanPath, "unfinished plan");
			File.WriteAllText(scenarioLogPath, "scenario log");
			File.WriteAllText(unrelatedFilePath, "unrelated");

			ScenarioBatchPlanWriter.PrepareLogDirectory(logDirectory);
			ScenarioBatchPlanWriter.PrepareLogDirectory(logDirectory);

			Assert.IsFalse(File.Exists(planPath));
			Assert.IsFalse(File.Exists(temporaryPlanPath));
			Assert.IsTrue(File.Exists(scenarioLogPath));
			Assert.IsTrue(File.Exists(unrelatedFilePath));
		}

		[TestMethod]
		public void Write_WritesParsableJsonWithoutBomAndPreservesUnicode()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string logDirectory = System.IO.Path.Combine(temporaryDirectory.Path, "Log");
			Directory.CreateDirectory(logDirectory);
			var plan = new ScenarioBatchPlan
			{
				SchemaVersion = 1,
				ExpectedScenarioCount = 2,
				Scenarios = new List<ScenarioBatchPlanScenario>
				{
					new ScenarioBatchPlanScenario
					{
						Sequence = 1,
						RelativePath = "01_日本語/同名.scenario"
					},
					new ScenarioBatchPlanScenario
					{
						Sequence = 2,
						RelativePath = "02_日本語/同名.scenario"
					}
				}
			};

			ScenarioBatchPlanWriter.Write(logDirectory, plan);

			string planPath = System.IO.Path.Combine(logDirectory, "ScenarioBatchPlan.json");
			byte[] planBytes = File.ReadAllBytes(planPath);
			Assert.IsFalse(
				planBytes.Length >= 3 &&
				planBytes[0] == 0xEF &&
				planBytes[1] == 0xBB &&
				planBytes[2] == 0xBF,
				"Plan JSON must not contain a UTF-8 BOM.");

			string json = Encoding.UTF8.GetString(planBytes);
			var document = new JavaScriptSerializer()
				.DeserializeObject(json) as Dictionary<string, object>;

			Assert.IsNotNull(document);
			Assert.AreEqual(1, document["SchemaVersion"]);
			Assert.AreEqual(2, document["ExpectedScenarioCount"]);
			Assert.IsInstanceOfType(document["Scenarios"], typeof(object[]));

			object[] actualScenarios = (object[])document["Scenarios"];
			Assert.HasCount(2, actualScenarios);

			var firstScenario = (Dictionary<string, object>)actualScenarios[0];
			var secondScenario = (Dictionary<string, object>)actualScenarios[1];
			Assert.AreEqual(1, firstScenario["Sequence"]);
			Assert.AreEqual("01_日本語/同名.scenario", firstScenario["RelativePath"]);
			Assert.AreEqual(2, secondScenario["Sequence"]);
			Assert.AreEqual("02_日本語/同名.scenario", secondScenario["RelativePath"]);
			Assert.IsFalse(Directory.GetFiles(logDirectory).Any(path => path.EndsWith(".tmp", StringComparison.Ordinal)));
		}

		[TestMethod]
		public void Write_MoveFailureRemovesTemporaryFileAndPreservesExistingPlan()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string logDirectory = System.IO.Path.Combine(temporaryDirectory.Path, "Log");
			Directory.CreateDirectory(logDirectory);
			string planPath = System.IO.Path.Combine(logDirectory, "ScenarioBatchPlan.json");
			string originalContents = "existing plan";
			File.WriteAllText(planPath, originalContents);
			var plan = new ScenarioBatchPlan
			{
				SchemaVersion = 1,
				ExpectedScenarioCount = 0,
				Scenarios = new List<ScenarioBatchPlanScenario>()
			};

			Assert.ThrowsExactly<IOException>(() => ScenarioBatchPlanWriter.Write(logDirectory, plan));

			Assert.AreEqual(originalContents, File.ReadAllText(planPath));
			Assert.IsFalse(File.Exists(planPath + ".tmp"));
		}
	}
}
