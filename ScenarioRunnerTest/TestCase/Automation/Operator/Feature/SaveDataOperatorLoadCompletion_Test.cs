using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Operator.Feature
{
	[TestClass]
	public class SaveDataOperatorLoadCompletion_Test
	{
		// LC-01..04, LC-06: every sequence must stop at its first completed observation.
		[TestMethod]
		[DataRow("EE", false)]
		[DataRow("DE", false)]
		[DataRow("EDE", false)]
		[DataRow("DDE", false)]
		[DataRow("EE", true)]
		[DataRow("DE", true)]
		[DataRow("EDE", true)]
		[DataRow("DDE", true)]
		public void WaitForLoadCompleted_StopsAtExpectedObservation(string observations, bool late)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int attempts = 0;
			SaveDataOperator.WaitForLoadCompleted(() =>
			{
				Assert.IsTrue(attempts < observations.Length, "Unexpected observation after completion.");
				bool enabled = observations[attempts++] == 'E';
				if (late && attempts == observations.Length)
				{
					clock.AdvanceTicks(60000);
				}
				return enabled;
			}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			Assert.AreEqual(observations.Length, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, attempts - 1).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// LC-05: disabled throughout, only one enabled observation, no observation.
		[TestMethod]
		[DataRow("Disabled", 50)]
		[DataRow("EnabledOnce", 1)]
		[DataRow("Expired", 0)]
		public void WaitForLoadCompleted_IncompleteOrExpiredTimesOut(string condition, int expectedAttempts)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (condition == "Expired")
			{
				clock.AdvanceTicks(50000);
			}
			int attempts = 0;
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => SaveDataOperator.WaitForLoadCompleted(() =>
			{
				attempts++;
				if (condition == "EnabledOnce")
				{
					clock.AdvanceTicks(50000);
					return true;
				}
				return false;
			}, budget, new PollingWaiter(clock, scheduler)));
			Assert.AreEqual("Load operation did not complete within 5000 ms.", error.Message);
			Assert.AreEqual(expectedAttempts, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, condition == "Disabled" ? 50 : 0).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// LC-07
		[TestMethod]
		public void WaitForLoadCompleted_RepeatedWaitDoesNotRetainDisabledObservation()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int attempts = 0;
			SaveDataOperator.WaitForLoadCompleted(() => ++attempts == 2, TimeBudget.Start(5000, clock), waiter);
			Assert.AreEqual(2, attempts);
			attempts = 0;
			SaveDataOperator.WaitForLoadCompleted(() => { attempts++; return true; }, TimeBudget.Start(5000, clock), waiter);
			Assert.AreEqual(2, attempts);
			CollectionAssert.AreEqual(new[] { 100, 100 }, scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForLoadCompleted_ObservationExceptionIsPropagated(bool late)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var expected = new InvalidOperationException("IsEnabled failed");
			var actual = Assert.ThrowsExactly<InvalidOperationException>(() => SaveDataOperator.WaitForLoadCompleted(() =>
			{
				if (late)
				{
					clock.AdvanceTicks(60000);
				}
				throw expected;
			}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler)));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
			Assert.AreEqual(0, scheduler.YieldCount);
		}
	}
}
