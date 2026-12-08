using System;

namespace ScenarioRunner.Waiting
{
	internal sealed class WaitResult<T>
	{
		private readonly T mValue;

		private WaitResult(bool isSuccess, T value)
		{
			IsSuccess = isSuccess;
			mValue = value;
		}

		internal bool IsSuccess { get; }

		internal T Value
		{
			get
			{
				if (!IsSuccess)
				{
					throw new InvalidOperationException("A timed out wait has no result value.");
				}

				return mValue;
			}
		}

		internal static WaitResult<T> Success(T value)
		{
			return new WaitResult<T>(true, value);
		}

		internal static WaitResult<T> Timeout()
		{
			return new WaitResult<T>(false, default(T));
		}
	}
}
