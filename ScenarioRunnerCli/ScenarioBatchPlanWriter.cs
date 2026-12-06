using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace ScenarioRunnerCli
{
	internal static class ScenarioBatchPlanWriter
	{
		private const string PLAN_FILE_NAME = "ScenarioBatchPlan.json";

		public static void PrepareLogDirectory(string logDirectoryPath)
		{
			Directory.CreateDirectory(logDirectoryPath);

			string planFilePath = Path.Combine(logDirectoryPath, PLAN_FILE_NAME);
			string temporaryFilePath = getTemporaryFilePath(logDirectoryPath);

			deleteIfExists(planFilePath);
			deleteIfExists(temporaryFilePath);
		}

		public static ScenarioBatchPlan Create(string directoryPath, string[] scenarioPaths)
		{
			var scenarios = new List<ScenarioBatchPlanScenario>(scenarioPaths.Length);

			for (int index = 0; index < scenarioPaths.Length; index++)
			{
				scenarios.Add(new ScenarioBatchPlanScenario
				{
					Sequence = index + 1,
					RelativePath = getRelativePath(directoryPath, scenarioPaths[index])
				});
			}

			return new ScenarioBatchPlan
			{
				SchemaVersion = ScenarioBatchPlan.SCHEMA_VERSION,
				ExpectedScenarioCount = scenarios.Count,
				Scenarios = scenarios
			};
		}

		public static void Write(string logDirectoryPath, ScenarioBatchPlan plan)
		{
			string planFilePath = Path.Combine(logDirectoryPath, PLAN_FILE_NAME);
			string temporaryFilePath = getTemporaryFilePath(logDirectoryPath);
			bool moved = false;

			try
			{
				var serializer = new DataContractJsonSerializer(typeof(ScenarioBatchPlan));

				using (var stream = new FileStream(temporaryFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				using (XmlDictionaryWriter writer = JsonReaderWriterFactory.CreateJsonWriter(
					stream,
					new UTF8Encoding(false),
					false,
					true))
				{
					serializer.WriteObject(writer, plan);
				}

				File.Move(temporaryFilePath, planFilePath);
				moved = true;
			}
			finally
			{
				if (!moved && File.Exists(temporaryFilePath))
				{
					File.Delete(temporaryFilePath);
				}
			}
		}

		private static string getRelativePath(string directoryPath, string filePath)
		{
			string relativePath = filePath.Substring(directoryPath.Length);

			return relativePath
				.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
				.Replace('\\', '/');
		}

		private static string getTemporaryFilePath(string logDirectoryPath)
		{
			return Path.Combine(logDirectoryPath, PLAN_FILE_NAME + ".tmp");
		}

		private static void deleteIfExists(string filePath)
		{
			if (File.Exists(filePath))
			{
				File.Delete(filePath);
			}
		}
	}
}
