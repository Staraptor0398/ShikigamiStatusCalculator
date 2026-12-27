using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Waiting
{
	[TestClass]
	public class TimeBudget_Test
	{
		// TB-A01～A07
		[TestMethod]
		[DataRow(0L, 0L, 5000, false)]
		[DataRow(12345L, 1234L, 3765, false)]
		[DataRow(49990L, 4999L, 1, false)]
		[DataRow(49999L, 4999L, 0, false)]
		[DataRow(50000L, 5000L, 0, true)]
		[DataRow(50001L, 5000L, 0, true)]
		[DataRow(60000L, 6000L, 0, true)]
		public void Observe_ElapsedAndRemaining(long ticks, long elapsed, int remaining, bool expired)
		{
			var clock = new FakeTimeSource(10000, 123456);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			assertBudget(budget, 0, 5000, false);
			clock.AdvanceTicks(ticks);
			assertBudget(budget, elapsed, remaining, expired);
			assertBudget(budget, elapsed, remaining, expired);
			Assert.AreEqual(123456L + ticks, clock.Timestamp);
		}

		// TB-A06
		[TestMethod]
		public void Observe_ElapsedContinuesAfterExpiration()
		{
			var clock = new FakeTimeSource(10000, 123456);
			TimeBudget budget = TimeBudget.Start(5000, clock);

			assertBudget(budget, 0, 5000, false);

			clock.AdvanceTicks(50001);
			assertBudget(budget, 5000, 0, true);

			clock.AdvanceTicks(9999);
			assertBudget(budget, 6000, 0, true);

			Assert.AreEqual(183456L, clock.Timestamp);
		}

		// TB-A08
		[TestMethod]
		public void Observe_ReadsCurrentTimestampOncePerCall()
		{
			var clock = new FakeTimeSource();
			TimeBudget budget = TimeBudget.Start(5000, clock);
			Assert.AreEqual(1, clock.TimestampReadCount);
			Assert.IsFalse(budget.IsExpired);
			Assert.AreEqual(2, clock.TimestampReadCount);
			clock.AdvanceTicks(10);
			Assert.AreEqual(1L, budget.ElapsedMilliseconds);
			Assert.AreEqual(3, clock.TimestampReadCount);
			clock.AdvanceTicks(10);
			Assert.AreEqual(4998, budget.RemainingMilliseconds);
			Assert.AreEqual(4, clock.TimestampReadCount);
			clock.AdvanceTicks(49970);
			Assert.AreEqual(1, budget.GetSleepMilliseconds(100));
			Assert.AreEqual(5, clock.TimestampReadCount);
		}

		// TB-B01～B05
		[TestMethod]
		[DataRow(1000L, 5, 5L, 4L)]
		[DataRow(1500L, 1, 2L, 0L)]
		[DataRow(3000L, 2, 6L, 1L)]
		[DataRow(1500L, 3, 5L, 2L)]
		[DataRow(10000000L, 5000, 50000000L, 4999L)]
		[DataRow(1000000L, 5000, 5000000L, 4999L)]
		public void Start_DeadlineUsesCeilingTicks(long frequency, int timeout, long deadline, long elapsedBefore)
		{
			var clock = new FakeTimeSource(frequency);
			TimeBudget budget = TimeBudget.Start(timeout, clock);
			clock.AdvanceTicks(deadline - 1);
			assertBudget(budget, elapsedBefore, frequency == 1000 ? 1 : 0, false);
			clock.AdvanceTicks(1);
			assertBudget(budget, timeout, 0, true);
		}

		[TestMethod]
		public void Observe_UsesQuantizedDeadline()
		{
			var clock = new FakeTimeSource(1500);
			TimeBudget budget = TimeBudget.Start(3, clock);
			clock.AdvanceTicks(1);
			assertBudget(budget, 0, 2, false);
			Assert.AreEqual(2, budget.GetSleepMilliseconds(100));
		}

		// TB-C
		[TestMethod]
		[DataRow(0L, 100, 100)]
		[DataRow(45000L, 100, 100)]
		[DataRow(49000L, 100, 100)]
		[DataRow(49500L, 100, 50)]
		[DataRow(49981L, 100, 1)]
		[DataRow(49991L, 100, 0)]
		[DataRow(50000L, 100, 0)]
		[DataRow(51000L, 100, 0)]
		[DataRow(0L, 1, 1)]
		[DataRow(0L, int.MaxValue, 5000)]
		public void GetSleepMilliseconds_LimitsRequest(long ticks, int interval, int expected)
		{
			var clock = new FakeTimeSource();
			TimeBudget budget = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(ticks);
			Assert.AreEqual(expected, budget.GetSleepMilliseconds(interval));
			Assert.AreEqual(expected, budget.GetSleepMilliseconds(interval));
			Assert.AreEqual(ticks, clock.Timestamp);
			Assert.AreEqual(ticks >= 50000, budget.IsExpired);
		}

		// TB-D01～D02
		[TestMethod]
		public void Start_IndependentAndSharedBudgets()
		{
			var clock = new FakeTimeSource(1000);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(2000);
			TimeBudget independent = TimeBudget.Start(5000, clock);
			TimeBudget shared = parent;
			Assert.AreSame(parent, shared);
			assertBudget(shared, 2000, 3000, false);
			assertBudget(independent, 0, 5000, false);
			clock.AdvanceTicks(3000);
			assertBudget(parent, 5000, 0, true);
			assertBudget(shared, 5000, 0, true);
			assertBudget(independent, 3000, 2000, false);
		}

		// TB-D03～D04
		[TestMethod]
		[DataRow(2000L, 1000, 1000, 2000, false)]
		[DataRow(4500L, 1000, 500, 0, true)]
		public void CreateChild_UsesEarlierDeadline(long start, int timeout, int remaining, int parentRemaining, bool parentExpired)
		{
			var clock = new FakeTimeSource(1000);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(start);
			TimeBudget child = parent.CreateChild(timeout);
			assertBudget(child, 0, remaining, false);
			clock.AdvanceTicks(remaining);
			assertBudget(child, remaining, 0, true);
			assertBudget(parent, start + remaining, parentRemaining, parentExpired);
		}

		// TB-D05
		[TestMethod]
		[DataRow(5000L)]
		[DataRow(6000L)]
		public void CreateChild_ExpiredParent(long ticks)
		{
			var clock = new FakeTimeSource(1000);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(ticks);
			TimeBudget child = parent.CreateChild(1000);
			assertBudget(child, 0, 0, true);
			clock.AdvanceTicks(50);
			assertBudget(child, 50, 0, true);
			assertBudget(parent, ticks + 50, 0, true);
		}

		// TB-D06～D08
		[TestMethod]
		public void CreateChild_NestedAndIndependentClocks()
		{
			var clock = new FakeTimeSource(1000);
			var otherClock = new FakeTimeSource(1000);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			TimeBudget other = TimeBudget.Start(5000, otherClock);
			clock.AdvanceTicks(2000);
			TimeBudget child = parent.CreateChild(1000);
			clock.AdvanceTicks(500);
			TimeBudget nested = child.CreateChild(2000);
			TimeBudget sibling = parent.CreateChild(2000);
			clock.AdvanceTicks(500);
			assertBudget(child, 1000, 0, true);
			assertBudget(nested, 500, 0, true);
			assertBudget(sibling, 500, 1500, false);
			assertBudget(parent, 3000, 2000, false);
			assertBudget(other, 0, 5000, false);
			clock.AdvanceTicks(1500);
			assertBudget(sibling, 2000, 0, true);
			assertBudget(parent, 4500, 500, false);
		}

		// TB-E
		[TestMethod]
		[DataRow(0)]
		[DataRow(-1)]
		[DataRow(int.MinValue)]
		public void Validate_NonPositiveArguments(int value)
		{
			var clock = new FakeTimeSource();
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TimeBudget.Start(value, clock)).ParamName);
			Assert.AreEqual(0, clock.TimestampReadCount);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => parent.CreateChild(value)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => parent.GetSleepMilliseconds(value)).ParamName);
			Assert.AreEqual(1, clock.TimestampReadCount);
			assertBudget(parent, 0, 5000, false);
		}

		[TestMethod]
		public void Start_NullTimeSource()
		{
			Assert.AreEqual("timeSource", Assert.ThrowsExactly<ArgumentNullException>(() => TimeBudget.Start(1, null!)).ParamName);
		}

		[TestMethod]
		[DataRow(0L)]
		[DataRow(-1L)]
		public void Start_InvalidFrequency(long frequency)
		{
			var clock = new InvalidFrequencyTimeSource(frequency);
			Assert.AreEqual("timeSource", Assert.ThrowsExactly<ArgumentException>(() => TimeBudget.Start(1, clock)).ParamName);
			Assert.AreEqual(0, clock.TimestampReadCount);
		}

		// TB-F01～F02
		[TestMethod]
		[DataRow(10000000L, 21474836470000L)]
		[DataRow(1L, 2147484L)]
		public void Start_MaximumTimeout(long frequency, long deadline)
		{
			var clock = new FakeTimeSource(frequency);
			TimeBudget budget = TimeBudget.Start(int.MaxValue, clock);
			Assert.AreEqual(int.MaxValue, budget.RemainingMilliseconds);
			Assert.AreEqual(int.MaxValue, budget.GetSleepMilliseconds(int.MaxValue));
			clock.AdvanceTicks(deadline - 1);
			Assert.IsFalse(budget.IsExpired);
			clock.AdvanceTicks(1);
			Assert.IsTrue(budget.IsExpired);
			Assert.AreEqual(0, budget.RemainingMilliseconds);
		}

		// TB-F03
		[TestMethod]
		public void Observe_LargeFrequencyWithoutIntermediateOverflow()
		{
			long frequency = long.MaxValue / 2;
			var clock = new FakeTimeSource(frequency);
			TimeBudget budget = TimeBudget.Start(1000, clock);
			clock.AdvanceTicks(frequency - 1);
			assertBudget(budget, 999, 0, false);
			clock.AdvanceTicks(1);
			assertBudget(budget, 1000, 0, true);
		}

		// TB-F04～F05
		[TestMethod]
		public void Start_UnrepresentableDurationOrDeadline()
		{
			Assert.ThrowsExactly<OverflowException>(() => TimeBudget.Start(3000, new FakeTimeSource(long.MaxValue / 2)));
			Assert.ThrowsExactly<OverflowException>(() => TimeBudget.Start(20, new FakeTimeSource(1000, long.MaxValue - 10)));
		}

		// TB-F06
		[TestMethod]
		public void CreateChild_AvoidsOverflowBeyondParentDeadline()
		{
			var clock = new FakeTimeSource(1000, long.MaxValue - 1000);
			TimeBudget parent = TimeBudget.Start(900, clock);
			clock.AdvanceTicks(800);
			TimeBudget child = parent.CreateChild(int.MaxValue);
			assertBudget(child, 0, 100, false);
			clock.AdvanceTicks(100);
			assertBudget(child, 100, 0, true);
			assertBudget(parent, 900, 0, true);
		}

		// TB-F07
		[TestMethod]
		public void Observe_UnrepresentableElapsedMilliseconds()
		{
			var clock = new FakeTimeSource(1);
			TimeBudget budget = TimeBudget.Start(1, clock);
			clock.AdvanceTicks(long.MaxValue / 1000 + 1);
			Assert.ThrowsExactly<OverflowException>(() => { _ = budget.ElapsedMilliseconds; });
			Assert.IsTrue(budget.IsExpired);
			Assert.AreEqual(0, budget.RemainingMilliseconds);
		}

		private static void assertBudget(TimeBudget budget, long elapsed, int remaining, bool expired)
		{
			Assert.AreEqual(elapsed, budget.ElapsedMilliseconds);
			Assert.AreEqual(remaining, budget.RemainingMilliseconds);
			Assert.AreEqual(expired, budget.IsExpired);
		}

		private sealed class InvalidFrequencyTimeSource : ITimeSource
		{
			internal InvalidFrequencyTimeSource(long frequency)
			{
				Frequency = frequency;
			}

			public long Frequency { get; }
			internal int TimestampReadCount { get; private set; }

			public long GetTimestamp()
			{
				TimestampReadCount++;
				return 0;
			}
		}
	}
}
