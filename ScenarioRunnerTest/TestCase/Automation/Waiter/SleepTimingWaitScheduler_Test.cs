using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Waiter
{
	[TestClass]
	public class SleepTimingWaitScheduler_Test
	{
		// ST-A01
		[TestMethod]
		public void Constructor_InitializesWithoutObservingClockOrScheduler()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int reads = 0;
			var timing = new SleepTimingWaitScheduler(scheduler, () =>
			{
				reads++;
				return clock.Timestamp / 10;
			});

			Assert.AreEqual(0L, timing.SleepMilliseconds);
			Assert.AreEqual(0, reads);
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		// ST-A02/A03
		[TestMethod]
		[DataRow(130)]
		[DataRow(80)]
		public void Sleep_RecordsActualDurationAndPreservesRequest(int actualMs)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(actualMs * 10L);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);

			timing.Sleep(100);

			Assert.AreEqual((long)actualMs, timing.SleepMilliseconds);
			CollectionAssert.AreEqual(new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// ST-A04/A06
		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void Sleep_AccumulatesOnlySleepIntervals(bool interleaveOtherWork)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(scheduler.SleepRequests.Count == 1 ? 1000 : 1200);
			scheduler.YieldAction = () => clock.AdvanceTicks(50);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);

			timing.Sleep(100);
			Assert.AreEqual(100L, timing.SleepMilliseconds);
			if (interleaveOtherWork)
			{
				clock.AdvanceTicks(300);
				timing.Yield();
				Assert.AreEqual(100L, timing.SleepMilliseconds);
			}
			timing.Sleep(70);

			Assert.AreEqual(220L, timing.SleepMilliseconds);
			CollectionAssert.AreEqual(new[] { 100, 70 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(interleaveOtherWork ? 1 : 0, scheduler.YieldCount);
			Assert.AreEqual(interleaveOtherWork ? 2550L : 2200L, clock.Timestamp);
		}

		// ST-A05
		[TestMethod]
		public void Sleep_DoesNotIncludeTimeBeforeOrAfterCall()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(1300);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);

			clock.AdvanceTicks(2300);
			timing.Sleep(100);
			clock.AdvanceTicks(400);

			Assert.AreEqual(4000L, clock.Timestamp);
			Assert.AreEqual(130L, timing.SleepMilliseconds);
		}

		// ST-A07
		[TestMethod]
		[DataRow(0)]
		[DataRow(50)]
		public void Yield_DelegatesWithoutReadingMeasurementClock(int ticks)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.YieldAction = () => clock.AdvanceTicks(ticks);
			int reads = 0;
			var timing = new SleepTimingWaitScheduler(scheduler, () =>
			{
				reads++;
				return clock.Timestamp / 10;
			});

			timing.Yield();

			Assert.AreEqual((long)ticks, clock.Timestamp);
			Assert.AreEqual(0L, timing.SleepMilliseconds);
			Assert.AreEqual(0, reads);
			CollectionAssert.AreEqual(new[] { "Yield" }, scheduler.Events.ToArray());
		}

		// ST-A08
		[TestMethod]
		public void Sleep_ReadsMeasurementClockImmediatelyBeforeAndAfterDelegation()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var events = new List<string>();
			scheduler.SleepAction = milliseconds =>
			{
				events.Add($"Sleep:{milliseconds}");
				clock.AdvanceTicks(milliseconds * 10L);
			};
			var timing = new SleepTimingWaitScheduler(scheduler, () =>
			{
				events.Add($"Read:{clock.Timestamp / 10}");
				return clock.Timestamp / 10;
			});

			timing.Sleep(100);
			timing.Sleep(60);

			CollectionAssert.AreEqual(new[] { "Read:0", "Sleep:100", "Read:100", "Read:100", "Sleep:60", "Read:160" }, events.ToArray());
			Assert.AreEqual(160L, timing.SleepMilliseconds);
		}

		// ST-A09/A10: preserve integer endpoint differences.
		[TestMethod]
		[DataRow(1, 8, 0)]
		[DataRow(9, 2, 1)]
		public void Sleep_UsesIntegerMeasurementEndpointDifference(int startTicks, int actualTicks, int expectedMs)
		{
			var clock = new FakeTimeSource(startTimestamp: startTicks);
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(actualTicks);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);

			timing.Sleep(1);

			Assert.AreEqual((long)expectedMs, timing.SleepMilliseconds);
			CollectionAssert.AreEqual(new[] { 1 }, scheduler.SleepRequests.ToArray());
		}

		// ST-B01/B02
		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void Sleep_ExceptionAccumulatesPartialDurationAndPropagatesSameException(bool priorSleep)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			if (priorSleep)
			{
				timing.Sleep(100);
			}
			var expected = new InvalidOperationException("Sleep failed");
			scheduler.SleepAction = _ =>
			{
				clock.AdvanceTicks(400);
				throw expected;
			};

			var actual = Assert.ThrowsExactly<InvalidOperationException>(() => timing.Sleep(100));

			Assert.AreSame(expected, actual);
			Assert.AreEqual(priorSleep ? 140L : 40L, timing.SleepMilliseconds);
			CollectionAssert.AreEqual(priorSleep ? new[] { 100, 100 } : new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// ST-B03
		[TestMethod]
		public void Yield_ExceptionDoesNotChangeAccumulatedSleep()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int reads = 0;
			var timing = new SleepTimingWaitScheduler(scheduler, () =>
			{
				reads++;
				return clock.Timestamp / 10;
			});
			timing.Sleep(100);
			var expected = new InvalidOperationException("Yield failed");
			scheduler.YieldAction = () =>
			{
				clock.AdvanceTicks(50);
				throw expected;
			};

			var actual = Assert.ThrowsExactly<InvalidOperationException>(() => timing.Yield());

			Assert.AreSame(expected, actual);
			Assert.AreEqual(100L, timing.SleepMilliseconds);
			Assert.AreEqual(2, reads);
			CollectionAssert.AreEqual(new[] { "Sleep", "Yield" }, scheduler.Events.ToArray());
			Assert.AreEqual(1050L, clock.Timestamp);
		}

		// ST-B04
		[TestMethod]
		[DataRow(true, "inner")]
		[DataRow(false, "getElapsedMilliseconds")]
		public void Constructor_RejectsNullDependencies(bool nullInner, string parameterName)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			Func<long> getElapsedMilliseconds = () => clock.GetTimestamp() / 10;

			var error = Assert.ThrowsExactly<ArgumentNullException>(() => new SleepTimingWaitScheduler(
				nullInner ? null! : scheduler,
				nullInner ? getElapsedMilliseconds : null!));

			Assert.AreEqual(parameterName, error.ParamName);
			Assert.AreEqual(0, scheduler.Events.Count);
			Assert.AreEqual(0, clock.TimestampReadCount);
		}

		// ST-B05
		[TestMethod]
		public void Decorators_SharingSchedulerKeepIndependentAccumulation()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var first = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			first.Sleep(100);
			var second = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			Assert.AreEqual(0L, second.SleepMilliseconds);
			second.Sleep(30);
			first.Sleep(20);

			Assert.AreEqual(120L, first.SleepMilliseconds);
			Assert.AreEqual(30L, second.SleepMilliseconds);
			CollectionAssert.AreEqual(new[] { 100, 30, 20 }, scheduler.SleepRequests.ToArray());
		}

		// ST-C01
		[TestMethod]
		public void WaitBeforeRetry_FullIntervalMeasuresOversleepWithoutExtendingBudget()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(1300);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var waiter = new PollingWaiter(clock, timing);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(48000);

			waiter.WaitBeforeRetry(budget, 100);

			CollectionAssert.AreEqual(new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(130L, timing.SleepMilliseconds);
			Assert.AreEqual(70, budget.RemainingMilliseconds);
			Assert.IsFalse(budget.IsExpired);
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// ST-C02: short sleeps and fractional remainder, no extra trial.
		[TestMethod]
		public void Wait_ShortSleepAndFractionalYieldOnlyCountSleep()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = milliseconds => clock.AdvanceTicks(scheduler.SleepRequests.Count == 1 ? 300L : milliseconds * 10L);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var waiter = new PollingWaiter(clock, timing);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			int attempts = 0;

			bool completed = waiter.Wait(() =>
			{
				attempts++;
				clock.AdvanceTicks(49491);
				return false;
			}, budget, 100);

			Assert.IsFalse(completed);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(new[] { 50, 20 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(9, scheduler.YieldCount);
			Assert.AreEqual(50L, timing.SleepMilliseconds);
			Assert.AreEqual(50000L, clock.Timestamp);
			Assert.IsTrue(budget.IsExpired);
		}

		// ST-C03
		[TestMethod]
		public void WaitBeforeRetry_FractionalRemainderOnlyYields()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var waiter = new PollingWaiter(clock, timing);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(49996);

			waiter.WaitBeforeRetry(budget, 100);

			Assert.AreEqual(0, scheduler.SleepRequests.Count);
			Assert.AreEqual(4, scheduler.YieldCount);
			Assert.AreEqual(0L, timing.SleepMilliseconds);
			Assert.AreEqual(50000L, clock.Timestamp);
			Assert.IsTrue(budget.IsExpired);
		}

		// ST-C04
		[TestMethod]
		public void WaitBeforeRetry_ExpiredBudgetDoesNotChangeExistingMeasurement()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var waiter = new PollingWaiter(clock, timing);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			waiter.WaitBeforeRetry(budget, 100);
			clock.AdvanceTicks(49000);

			waiter.WaitBeforeRetry(budget, 100);

			CollectionAssert.AreEqual(new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			Assert.AreEqual(100L, timing.SleepMilliseconds);
			Assert.IsTrue(budget.IsExpired);
		}

		// ST-C05
		[TestMethod]
		public void Wait_OversleepPastDeadlinePreventsAdditionalTrial()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = _ => clock.AdvanceTicks(1600);
			var timing = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var waiter = new PollingWaiter(clock, timing);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			int attempts = 0;

			bool completed = waiter.Wait(() =>
			{
				attempts++;
				clock.AdvanceTicks(48500);
				return false;
			}, budget, 100);

			Assert.IsFalse(completed);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(160L, timing.SleepMilliseconds);
			Assert.AreEqual(50100L, clock.Timestamp);
			Assert.AreEqual(0, scheduler.YieldCount);
			Assert.IsTrue(budget.IsExpired);
		}

		// ST-C06
		[TestMethod]
		public void WaitBeforeRetry_MultipleRetriesAccumulateWithinOneWaitOnly()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var firstTiming = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var firstWaiter = new PollingWaiter(clock, firstTiming);
			TimeBudget firstBudget = TimeBudget.Start(5000, clock);
			firstWaiter.WaitBeforeRetry(firstBudget, 100);
			clock.AdvanceTicks(300);
			firstWaiter.WaitBeforeRetry(firstBudget, 100);
			Assert.AreEqual(200L, firstTiming.SleepMilliseconds);

			var secondTiming = new SleepTimingWaitScheduler(scheduler, () => clock.Timestamp / 10);
			var secondWaiter = new PollingWaiter(clock, secondTiming);
			Assert.AreEqual(0L, secondTiming.SleepMilliseconds);
			secondWaiter.WaitBeforeRetry(TimeBudget.Start(5000, clock), 60);

			Assert.AreEqual(200L, firstTiming.SleepMilliseconds);
			Assert.AreEqual(60L, secondTiming.SleepMilliseconds);
			CollectionAssert.AreEqual(new[] { 100, 100, 60 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}
	}
}
