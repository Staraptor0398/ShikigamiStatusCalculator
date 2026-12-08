using ScenarioRunner.Waiting;

namespace ScenarioRunnerTest.TestUtil.Waiting
{
	internal sealed class FakeWaitScheduler : IWaitScheduler
	{
		private const int MAX_CALL_COUNT = 10000;
		private readonly FakeTimeSource mTimeSource;

		internal FakeWaitScheduler(FakeTimeSource timeSource)
		{
			mTimeSource = timeSource ?? throw new ArgumentNullException(nameof(timeSource));
		}

		internal List<int> SleepRequests { get; } = new List<int>();
		internal int YieldCount { get; private set; }
		internal List<string> Events { get; } = new List<string>();
		internal Action<int>? SleepAction { get; set; }
		internal Action? YieldAction { get; set; }

		public void Sleep(int milliseconds)
		{
			checkCallCount();
			if (milliseconds <= 0)
			{
				throw new InvalidOperationException("Sleep must be positive.");
			}

			SleepRequests.Add(milliseconds);
			Events.Add("Sleep");

			if (SleepAction != null)
			{
				SleepAction(milliseconds);
			}
			else
			{
				// 通常のテストでは1msが整数tickとなる時計を使用する。
				if (mTimeSource.Frequency % 1000 != 0)
				{
					throw new InvalidOperationException("Specify SleepAction for a fractional tick frequency.");
				}
				mTimeSource.AdvanceTicks(checked(milliseconds * (mTimeSource.Frequency / 1000)));
			}
		}

		public void Yield()
		{
			checkCallCount();
			YieldCount++;
			Events.Add("Yield");

			if (YieldAction != null)
			{
				YieldAction();
			}
			else
			{
				mTimeSource.AdvanceTicks(1);
			}
		}

		private void checkCallCount()
		{
			if (SleepRequests.Count + YieldCount >= MAX_CALL_COUNT)
			{
				throw new InvalidOperationException("The fake scheduler call limit was exceeded.");
			}
		}
	}
}
