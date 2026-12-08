using System;
using System.Diagnostics;

namespace ScenarioRunner.Waiting
{
	internal sealed class StopwatchTimeSource : ITimeSource
	{
		internal static StopwatchTimeSource Instance { get; } = new StopwatchTimeSource();

		private StopwatchTimeSource()
		{
		}

		public long Frequency
		{
			get
			{
				ensureHighResolution();
				return Stopwatch.Frequency;
			}
		}

		public long GetTimestamp()
		{
			ensureHighResolution();
			return Stopwatch.GetTimestamp();
		}

		private static void ensureHighResolution()
		{
			if (!Stopwatch.IsHighResolution)
			{
				throw new PlatformNotSupportedException("A high-resolution performance counter is required for waiting.");
			}
		}
	}
}
