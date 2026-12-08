namespace ScenarioRunner.Waiting
{
	internal interface ITimeSource
	{
		long Frequency { get; }

		long GetTimestamp();
	}
}
