using ScenarioRunnerCli;
using ScenarioRunnerTest.TestUtil;

namespace ScenarioRunnerTest.TestCase.ScenarioRunnerCli
{
	[TestClass]
	public class ScenarioFileFinder_Test
	{
		[TestMethod]
		public void Find_ReturnsScenarioFilesRecursivelyInOrdinalIgnoreCaseOrder()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string scenarioRoot = temporaryDirectory.Path;

			string thirdPath = createScenarioFile(
				System.IO.Path.Combine(scenarioRoot, "ZDir"),
				"SameName.scenario");

			string secondPath = createScenarioFile(
				scenarioRoot,
				"Middle.SCENARIO");

			string firstPath = createScenarioFile(
				System.IO.Path.Combine(scenarioRoot, "aDir", "Nested"),
				"SameName.scenario");

			File.WriteAllText(
				System.IO.Path.Combine(scenarioRoot, "Ignored.txt"),
				string.Empty);

			File.WriteAllText(
				System.IO.Path.Combine(scenarioRoot, "Ignored.scenario.bak"),
				string.Empty);

			string[] actual = ScenarioFileFinder.Find(
				scenarioRoot, out string resolvedDirectoryPath);

			Assert.AreEqual(scenarioRoot, resolvedDirectoryPath);
			CollectionAssert.AreEqual(
				new[] { firstPath, secondPath, thirdPath },
				actual);
		}

		[TestMethod]
		public void Find_ResolvesRelativeDirectoryPath()
		{
			string relativeDirectoryPath = $"ScenarioFileFinderTest_{Guid.NewGuid():N}";
			string expectedDirectoryPath = System.IO.Path.GetFullPath(relativeDirectoryPath);

			Directory.CreateDirectory(expectedDirectoryPath);

			try
			{
				string expectedScenarioPath = createScenarioFile(
					expectedDirectoryPath, "Valid.scenario");

				string[] actual = ScenarioFileFinder.Find(
					relativeDirectoryPath, out string resolvedDirectoryPath);

				Assert.AreEqual(expectedDirectoryPath, resolvedDirectoryPath);
				CollectionAssert.AreEqual(new[] { expectedScenarioPath }, actual);
			}
			finally
			{
				Directory.Delete(expectedDirectoryPath, true);
			}
		}

		[TestMethod]
		public void Find_ThrowsWhenDirectoryPathIsEmpty()
		{
			string?[] invalidPaths =
			{
				null,
				string.Empty,
				" ",
				"\t"
			};

			foreach (string? directoryPath in invalidPaths)
			{
				Assert.ThrowsExactly<ArgumentException>(() =>
					ScenarioFileFinder.Find(directoryPath!, out _));
			}
		}

		[TestMethod]
		public void Find_ThrowsWhenDirectoryDoesNotExist()
		{
			using var temporaryDirectory = new TemporaryDirectory();
			string missingDirectoryPath = System.IO.Path.Combine(
				temporaryDirectory.Path, "Missing");

			Assert.ThrowsExactly<DirectoryNotFoundException>(() =>
				ScenarioFileFinder.Find(missingDirectoryPath, out _));
		}

		[TestMethod]
		public void Find_ThrowsWhenDirectoryIsEmpty()
		{
			using var temporaryDirectory = new TemporaryDirectory();

			Assert.ThrowsExactly<InvalidOperationException>(() =>
				ScenarioFileFinder.Find(temporaryDirectory.Path, out _));
		}

		[TestMethod]
		public void Find_ThrowsWhenDirectoryContainsNoScenarioFiles()
		{
			using var temporaryDirectory = new TemporaryDirectory();

			File.WriteAllText(
				System.IO.Path.Combine(temporaryDirectory.Path, "Ignored.txt"),
				string.Empty);

			File.WriteAllText(
				System.IO.Path.Combine(temporaryDirectory.Path, "Ignored.scenario.bak"),
				string.Empty);

			Assert.ThrowsExactly<InvalidOperationException>(() =>
				ScenarioFileFinder.Find(temporaryDirectory.Path, out _));
		}

		private static string createScenarioFile(string directoryPath, string fileName)
		{
			Directory.CreateDirectory(directoryPath);

			string filePath = System.IO.Path.Combine(directoryPath, fileName);
			File.WriteAllText(filePath, string.Empty);

			return filePath;
		}
	}
}
