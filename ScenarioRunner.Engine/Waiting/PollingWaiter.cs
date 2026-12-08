using System;

namespace ScenarioRunner.Waiting
{
	internal sealed class PollingWaiter
	{
		private readonly ITimeSource mTimeSource;
		private readonly IWaitScheduler mScheduler;

		internal static PollingWaiter Default { get; } = new PollingWaiter(StopwatchTimeSource.Instance, ThreadWaitScheduler.Instance);

		internal PollingWaiter(ITimeSource timeSource, IWaitScheduler scheduler)
		{
			mTimeSource = timeSource ?? throw new ArgumentNullException(nameof(timeSource));
			mScheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
		}

		internal WaitResult<T> Wait<T>(Func<T> operation, Func<T, bool> isCompleted, int timeoutMs, int intervalMs)
		{
			validateOperation(operation, isCompleted);
			validateInterval(intervalMs);

			TimeBudget budget = TimeBudget.Start(timeoutMs, mTimeSource);

			return waitForResult(operation, isCompleted, budget, intervalMs);
		}

		internal WaitResult<T> Wait<T>(Func<T> operation, Func<T, bool> isCompleted, TimeBudget budget, int intervalMs)
		{
			validateOperation(operation, isCompleted);
			validateWait(budget, intervalMs);

			return waitForResult(operation, isCompleted, budget, intervalMs);
		}

		internal bool Wait(Func<bool> isCompleted, int timeoutMs, int intervalMs)
		{
			if (isCompleted == null)
			{
				throw new ArgumentNullException(nameof(isCompleted));
			}

			validateInterval(intervalMs);

			TimeBudget budget = TimeBudget.Start(timeoutMs, mTimeSource);

			return tryWait(isCompleted, value => value, budget, intervalMs, out _);
		}

		internal bool Wait(Func<bool> isCompleted, TimeBudget budget, int intervalMs)
		{
			if (isCompleted == null)
			{
				throw new ArgumentNullException(nameof(isCompleted));
			}

			validateWait(budget, intervalMs);

			return tryWait(isCompleted, value => value, budget, intervalMs, out _);
		}

		internal void WaitBeforeRetry(TimeBudget budget, int intervalMs)
		{
			validateWait(budget, intervalMs);

			int sleepMilliseconds = budget.GetSleepMilliseconds(intervalMs);

			if (sleepMilliseconds == intervalMs)
			{
				mScheduler.Sleep(sleepMilliseconds);
				return;
			}

			// 短縮経路では期限まで待機し、途中で新しい試行を開始しない。
			while (true)
			{
				if (sleepMilliseconds > 0)
				{
					mScheduler.Sleep(sleepMilliseconds);
				}
				else
				{
					if (budget.IsExpired)
					{
						return;
					}

					mScheduler.Yield();
				}

				sleepMilliseconds = budget.GetSleepMilliseconds(intervalMs);
			}
		}

		private WaitResult<T> waitForResult<T>(Func<T> operation, Func<T, bool> isCompleted, TimeBudget budget, int intervalMs)
		{
			return tryWait(operation, isCompleted, budget, intervalMs, out T value)
				? WaitResult<T>.Success(value)
				: WaitResult<T>.Timeout();
		}

		private bool tryWait<T>(Func<T> operation, Func<T, bool> isCompleted, TimeBudget budget, int intervalMs, out T value)
		{
			while (!budget.IsExpired)
			{
				T observedValue = operation();

				// 期限内に開始した試行は、期限を超えて成立しても成功として扱う。
				if (isCompleted(observedValue))
				{
					value = observedValue;
					return true;
				}

				WaitBeforeRetry(budget, intervalMs);
			}

			value = default(T);
			return false;
		}

		private static void validateOperation<T>(Func<T> operation, Func<T, bool> isCompleted)
		{
			if (operation == null)
			{
				throw new ArgumentNullException(nameof(operation));
			}

			if (isCompleted == null)
			{
				throw new ArgumentNullException(nameof(isCompleted));
			}
		}

		private static void validateWait(TimeBudget budget, int intervalMs)
		{
			if (budget == null)
			{
				throw new ArgumentNullException(nameof(budget));
			}

			validateInterval(intervalMs);
		}

		private static void validateInterval(int intervalMs)
		{
			if (intervalMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(intervalMs));
			}
		}
	}
}
