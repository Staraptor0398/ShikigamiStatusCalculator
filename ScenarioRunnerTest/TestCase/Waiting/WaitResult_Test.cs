using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Waiting
{
	[TestClass]
	public class WaitResult_Test
	{
		// WR-A01
		[TestMethod]
		public void Success_PreservesReference()
		{
			object value = new object();
			WaitResult<object> result = WaitResult<object>.Success(value);
			Assert.IsTrue(result.IsSuccess);
			Assert.AreSame(value, result.Value);
		}

		// WR-A02～A03
		[TestMethod]
		public void Success_PreservesDefaultValues()
		{
			assertSuccess(WaitResult<int>.Success(0), 0);
			assertSuccess(WaitResult<bool>.Success(false), false);
			assertSuccess(WaitResult<DateTime>.Success(default), default(DateTime));
			assertSuccess<string?>(WaitResult<string?>.Success(null), null);
		}

		// WR-A04
		[TestMethod]
		public void Timeout_HasNoValue()
		{
			assertTimeout(WaitResult<object>.Timeout());
			assertTimeout(WaitResult<int>.Timeout());
		}

		// WR-A05
		[TestMethod]
		public void Wait_AcceptsDefaultAndNull()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			assertSuccess(waiter.Wait(() => 0, value => value == 0, 5000, 100), 0);
			assertSuccess(waiter.Wait(() => false, value => !value, 5000, 100), false);
			assertSuccess<string?>(waiter.Wait<string?>(() => null, value => value == null, 5000, 100), null);
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		// WR-A06
		[TestMethod]
		public void Wait_TimeoutDoesNotExposeLastValue()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int attempts = 0;
			assertTimeout(waiter.Wait(() => ++attempts, _ => false, 200, 100));
			Assert.AreEqual(2, attempts);
			TimeBudget budget = TimeBudget.Start(100, clock);
			clock.AdvanceTicks(1000);
			assertTimeout(waiter.Wait(() => ++attempts, _ => true, budget, 100));
			Assert.AreEqual(2, attempts);
			CollectionAssert.AreEqual(new[] { 100, 100 }, scheduler.SleepRequests.ToArray());
		}

		private static void assertSuccess<T>(WaitResult<T> result, T expected)
		{
			Assert.IsTrue(result.IsSuccess);
			Assert.AreEqual(expected, result.Value);
		}

		private static void assertTimeout<T>(WaitResult<T> result)
		{
			Assert.IsFalse(result.IsSuccess);
			Assert.ThrowsExactly<InvalidOperationException>(() => { _ = result.Value; });
		}
	}
}
