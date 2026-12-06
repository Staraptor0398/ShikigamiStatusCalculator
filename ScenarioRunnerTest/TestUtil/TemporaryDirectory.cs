namespace ScenarioRunnerTest.TestUtil
{
	internal sealed class TemporaryDirectory : IDisposable
	{
		public string Path { get; }

		public TemporaryDirectory()
		{
			Path = System.IO.Path.Combine(
				System.IO.Path.GetTempPath(),
				$"ScenarioRunnerTest_{Guid.NewGuid():N}");

			Directory.CreateDirectory(Path);
		}

		public void Dispose()
		{
			if (Directory.Exists(Path))
			{
				Directory.Delete(Path, true);
			}
		}
	}
}
