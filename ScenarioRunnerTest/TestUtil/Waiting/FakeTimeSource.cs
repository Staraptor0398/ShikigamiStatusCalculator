using ScenarioRunner.Waiting;

namespace ScenarioRunnerTest.TestUtil.Waiting
{
	internal sealed class FakeTimeSource : ITimeSource
	{
		internal FakeTimeSource(long frequency = 10000, long startTimestamp = 0)
		{
			if (frequency <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(frequency));
			}
			if (startTimestamp < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(startTimestamp));
			}

			Frequency = frequency;
			Timestamp = startTimestamp;
		}

		public long Frequency { get; }
		internal long Timestamp { get; private set; }
		internal int TimestampReadCount { get; private set; }

		public long GetTimestamp()
		{
			TimestampReadCount++;
			return Timestamp;
		}

		internal void AdvanceTicks(long ticks)
		{
			if (ticks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticks));
			}

			Timestamp = checked(Timestamp + ticks);
		}
	}
}
