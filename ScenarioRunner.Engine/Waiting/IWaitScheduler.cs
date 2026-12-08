namespace ScenarioRunner.Waiting
{
	internal interface IWaitScheduler
	{
		void Sleep(int milliseconds);

		void Yield();
	}
}
