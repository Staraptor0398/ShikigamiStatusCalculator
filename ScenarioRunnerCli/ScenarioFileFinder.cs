using System;
using System.IO;

namespace ScenarioRunnerCli
{
	internal static class ScenarioFileFinder
	{
		public static string[] Find(string directoryPath, out string resolvedDirectoryPath)
		{
			if (string.IsNullOrWhiteSpace(directoryPath))
			{
				throw new ArgumentException("Scenario directory path is empty.", nameof(directoryPath));
			}

			resolvedDirectoryPath = Path.GetFullPath(directoryPath);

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

			return scenarioPaths;
		}
	}
}
