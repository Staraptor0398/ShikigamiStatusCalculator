using ScenarioRunner.Waiting;
using System;

namespace ScenarioRunner.Automation.Waiter
{
	internal sealed class SleepTimingWaitScheduler : IWaitScheduler
	{
		private readonly IWaitScheduler mInner;
		private readonly Func<long> mGetElapsedMilliseconds;

		internal long SleepMilliseconds { get; private set; }

		internal SleepTimingWaitScheduler(IWaitScheduler inner, Func<long> getElapsedMilliseconds)
		{
			mInner = inner ?? throw new ArgumentNullException(nameof(inner));
			mGetElapsedMilliseconds = getElapsedMilliseconds ?? throw new ArgumentNullException(nameof(getElapsedMilliseconds));
		}

		public void Sleep(int milliseconds)
		{
			long startedMs = mGetElapsedMilliseconds();

			try
			{
				mInner.Sleep(milliseconds);
			}
			finally
			{
				SleepMilliseconds += mGetElapsedMilliseconds() - startedMs;
			}
		}

		public void Yield()
		{
			mInner.Yield();
		}
	}
}
