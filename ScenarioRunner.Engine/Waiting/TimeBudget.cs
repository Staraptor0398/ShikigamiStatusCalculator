using System;

namespace ScenarioRunner.Waiting
{
	internal sealed class TimeBudget
	{
		private const int MILLISECONDS_PER_SECOND = 1000;

		private readonly ITimeSource mTimeSource;
		private readonly long mFrequency;
		private readonly long mStartTimestamp;
		private readonly long mDeadlineTimestamp;

		private TimeBudget(ITimeSource timeSource, long frequency, long startTimestamp, long deadlineTimestamp)
		{
			mTimeSource = timeSource;
			mFrequency = frequency;
			mStartTimestamp = startTimestamp;
			mDeadlineTimestamp = deadlineTimestamp;
		}

		internal static TimeBudget Start(int timeoutMs)
		{
			return Start(timeoutMs, StopwatchTimeSource.Instance);
		}

		internal static TimeBudget Start(int timeoutMs, ITimeSource timeSource)
		{
			if (timeoutMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(timeoutMs));
			}

			if (timeSource == null)
			{
				throw new ArgumentNullException(nameof(timeSource));
			}

			long frequency = timeSource.Frequency;

			if (frequency <= 0)
			{
				throw new ArgumentException("The time source frequency must be positive.", nameof(timeSource));
			}

			long startTimestamp = timeSource.GetTimestamp();
			long durationTicks = getDurationTicks(timeoutMs, frequency);
			long deadlineTimestamp = checked(startTimestamp + durationTicks);

			return new TimeBudget(timeSource, frequency, startTimestamp, deadlineTimestamp);
		}

		internal TimeBudget CreateChild(int timeoutMs)
		{
			if (timeoutMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(timeoutMs));
			}

			long startTimestamp = mTimeSource.GetTimestamp();
			long remainingTicks = getRemainingTicks(startTimestamp);
			long deadlineTimestamp = mDeadlineTimestamp;

			// 比較を先に行い、親の期限を超える不要なtick換算・加算を避ける。
			if (remainingTicks > 0 && timeoutMs <= getMilliseconds(remainingTicks, mFrequency))
			{
				long durationTicks = getDurationTicks(timeoutMs, mFrequency);
				deadlineTimestamp = checked(startTimestamp + durationTicks);
			}

			return new TimeBudget(mTimeSource, mFrequency, startTimestamp, deadlineTimestamp);
		}

		internal bool IsExpired => mTimeSource.GetTimestamp() >= mDeadlineTimestamp;

		internal long ElapsedMilliseconds
		{
			get
			{
				long elapsedTicks = checked(mTimeSource.GetTimestamp() - mStartTimestamp);
				return getMilliseconds(elapsedTicks, mFrequency);
			}
		}

		internal int RemainingMilliseconds
		{
			get
			{
				long remainingTicks = getRemainingTicks(mTimeSource.GetTimestamp());
				return (int)Math.Min(int.MaxValue, getMilliseconds(remainingTicks, mFrequency));
			}
		}

		internal int GetSleepMilliseconds(int intervalMs)
		{
			if (intervalMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(intervalMs));
			}

			return Math.Min(intervalMs, RemainingMilliseconds);
		}

		private long getRemainingTicks(long timestamp)
		{
			return timestamp >= mDeadlineTimestamp ? 0 : checked(mDeadlineTimestamp - timestamp);
		}

		private static long getDurationTicks(int milliseconds, long frequency)
		{
			// Timeoutのtick換算は切り上げ。周波数を商と余りに分けて乗算する。
			long wholeTicks = checked((frequency / MILLISECONDS_PER_SECOND) * milliseconds);
			long remainder = (frequency % MILLISECONDS_PER_SECOND) * milliseconds;
			long fractionalTicks = remainder / MILLISECONDS_PER_SECOND;

			if (remainder % MILLISECONDS_PER_SECOND != 0)
			{
				fractionalTicks++;
			}

			return checked(wholeTicks + fractionalTicks);
		}

		private static long getMilliseconds(long ticks, long frequency)
		{
			long wholeMilliseconds = checked((ticks / frequency) * MILLISECONDS_PER_SECOND);
			long remainder = ticks % frequency;
			long fractionalMilliseconds;

			if (remainder <= long.MaxValue / MILLISECONDS_PER_SECOND)
			{
				fractionalMilliseconds = remainder * MILLISECONDS_PER_SECOND / frequency;
			}
			else
			{
				// 極端な周波数でも中間乗算をoverflowさせず、整数msを厳密に切り捨てる。
				fractionalMilliseconds = getFractionalMilliseconds(remainder, frequency);
			}

			return checked(wholeMilliseconds + fractionalMilliseconds);
		}

		private static int getFractionalMilliseconds(long remainderTicks, long frequency)
		{
			// ceil(ms * frequency / 1000) <= remainderTicks を満たす最大msを求める。
			int lower = 0;
			int upper = MILLISECONDS_PER_SECOND;

			while (upper - lower > 1)
			{
				int middle = lower + (upper - lower) / 2;

				if (getDurationTicks(middle, frequency) <= remainderTicks)
				{
					lower = middle;
				}
				else
				{
					upper = middle;
				}
			}

			return lower;
		}
	}
}
