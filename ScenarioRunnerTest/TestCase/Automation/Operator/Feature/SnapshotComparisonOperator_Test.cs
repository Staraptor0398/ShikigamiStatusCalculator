using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Operator.Feature
{
	[TestClass]
	public class SnapshotComparisonOperator_Test
	{
		// SW-07: one true observation is sufficient; never click or search again.
		[TestMethod]
		[DataRow(1, false)]
		[DataRow(3, false)]
		[DataRow(1, true)]
		public void WaitForEnabled_FirstEnabledObservationSucceeds(int successAttempt, bool late)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int attempts = 0;
			SnapshotComparisonOperator.WaitForEnabled(() =>
			{
				attempts++;
				if (late)
				{
					clock.AdvanceTicks(60000);
				}
				return attempts == successAttempt;
			}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForEnabled_DisabledOrExpiredThrows(bool expired)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired)
			{
				clock.AdvanceTicks(50000);
			}
			int attempts = 0;
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => SnapshotComparisonOperator.WaitForEnabled(() =>
			{
				attempts++;
				clock.AdvanceTicks(49500);
				return false;
			}, budget, new PollingWaiter(clock, scheduler)));
			Assert.AreEqual("Element was not enabled within 5000 ms.", error.Message);
			Assert.AreEqual(expired ? 0 : 1, attempts);
			CollectionAssert.AreEqual(expired ? Array.Empty<int>() : new[] { 50 }, scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		public void WaitForEnabled_ObservationExceptionIsPropagated()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var expected = new OperationCanceledException("IsEnabled failed");
			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => SnapshotComparisonOperator.WaitForEnabled(() =>
			{
				clock.AdvanceTicks(60000);
				throw expected;
			}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler)));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}
	}
}
