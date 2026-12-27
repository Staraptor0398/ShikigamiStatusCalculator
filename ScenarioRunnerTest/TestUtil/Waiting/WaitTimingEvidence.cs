using ScenarioRunner.Log;
using System;
using System.IO;
using System.Linq;

namespace ScenarioRunnerTest.TestUtil.Waiting
{
	internal static class WaitTimingEvidence
	{
		internal static void Capture(
			ScenarioLogger logger,
			string sourceDirectory,
			string caseName)
		{
			string? root = Environment.GetEnvironmentVariable(
				"RH01_TIMING_EVIDENCE_DIR");

			if (string.IsNullOrWhiteSpace(root))
			{
				return;
			}

			logger.Dispose();

			string source = Directory.GetFiles(
				sourceDirectory, "*.log").Single();

			string destination = Path.Combine(root, caseName);

			Directory.CreateDirectory(destination);

			File.Copy(
				source,
				Path.Combine(destination, Path.GetFileName(source)));
		}
	}
}
