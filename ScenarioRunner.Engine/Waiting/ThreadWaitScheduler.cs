using System.Threading;

namespace ScenarioRunner.Waiting
{
	internal sealed class ThreadWaitScheduler : IWaitScheduler
	{
		internal static ThreadWaitScheduler Instance { get; } = new ThreadWaitScheduler();

		private ThreadWaitScheduler()
		{
		}

		public void Sleep(int milliseconds)
		{
			Thread.Sleep(milliseconds);
		}

		public void Yield()
		{
			Thread.Yield();
		}
	}
}
