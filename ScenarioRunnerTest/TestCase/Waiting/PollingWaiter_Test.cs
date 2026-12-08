using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Waiting
{
	[TestClass]
	public class PollingWaiter_Test
	{
		// PW-A01～A05: bool/Generic、独立/共有の4オーバーロード。
		[TestMethod]
		[DataRow(false, false, 1)]
		[DataRow(false, true, 1)]
		[DataRow(true, false, 1)]
		[DataRow(true, true, 1)]
		[DataRow(false, false, 3)]
		[DataRow(false, true, 3)]
		[DataRow(true, false, 3)]
		[DataRow(true, true, 3)]
		public void Wait_SuccessAndObservationOrder(bool generic, bool shared, int successAttempt)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			var starts = new List<long>();
			var observed = new List<object>();
			var judged = new List<object>();
			object expected = new object();
			Func<object> operation = () =>
			{
				starts.Add(clock.Timestamp);
				scheduler.Events.Add("Operation");
				clock.AdvanceTicks(200);
				object value = starts.Count == successAttempt ? expected : new object();
				observed.Add(value);
				return value;
			};
			Func<object, bool> predicate = value =>
			{
				scheduler.Events.Add("Predicate");
				judged.Add(value);
				return ReferenceEquals(expected, value);
			};

			if (generic)
			{
				WaitResult<object> result = shared ? waiter.Wait(operation, predicate, budget, 100) : waiter.Wait(operation, predicate, 5000, 100);
				Assert.IsTrue(result.IsSuccess);
				Assert.AreSame(expected, result.Value);
			}
			else
			{
				Func<bool> check = () => predicate(operation());
				Assert.IsTrue(shared ? waiter.Wait(check, budget, 100) : waiter.Wait(check, 5000, 100));
			}

			CollectionAssert.AreEqual(successAttempt == 1 ? new[] { 0L } : new[] { 0L, 1200L, 2400L }, starts.ToArray());
			CollectionAssert.AreEqual(successAttempt == 1 ? Array.Empty<int>() : new[] { 100, 100 }, scheduler.SleepRequests.ToArray());
			CollectionAssert.AreEqual(successAttempt == 1 ? new[] { "Operation", "Predicate" } : new[] { "Operation", "Predicate", "Sleep", "Operation", "Predicate", "Sleep", "Operation", "Predicate" }, scheduler.Events.ToArray());
			Assert.AreEqual(successAttempt, judged.Count);
			for (int i = 0; i < observed.Count; i++)
			{
				Assert.AreSame(observed[i], judged[i]);
			}
			Assert.AreEqual(successAttempt == 1 ? 200L : 2600L, clock.Timestamp);
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		// PW-B01～B04
		[TestMethod]
		[DataRow(49500L, 0L, false, 50, 50000L)]
		[DataRow(50000L, 0L, false, 0, 50000L)]
		[DataRow(60000L, 0L, false, 0, 60000L)]
		[DataRow(60000L, 0L, true, 0, 60000L)]
		[DataRow(49900L, 200L, true, 0, 50100L)]
		[DataRow(49900L, 200L, false, 0, 50100L)]
		public void Wait_OperationAndPredicateConsumeBudget(long operationTicks, long predicateTicks, bool success, int sleep, long end)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			object value = new object();
			int attempts = 0;
			int checks = 0;
			WaitResult<object> result = waiter.Wait(() =>
			{
				attempts++;
				clock.AdvanceTicks(operationTicks);
				return value;
			}, observed =>
			{
				checks++;
				Assert.AreSame(value, observed);
				clock.AdvanceTicks(predicateTicks);
				return success;
			}, 5000, 100);

			Assert.AreEqual(success, result.IsSuccess);
			if (success)
			{
				Assert.AreSame(value, result.Value);
			}
			else
			{
				Assert.ThrowsExactly<InvalidOperationException>(() => { _ = result.Value; });
			}
			Assert.AreEqual(1, attempts);
			Assert.AreEqual(1, checks);
			CollectionAssert.AreEqual(sleep == 0 ? Array.Empty<int>() : new[] { sleep }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			Assert.AreEqual(end, clock.Timestamp);
		}

		// PW-B05～B07
		[TestMethod]
		[DataRow(50000L, true, 0, false)]
		[DataRow(60000L, true, 0, false)]
		[DataRow(49999L, true, 1, true)]
		[DataRow(49999L, false, 1, false)]
		public void Wait_SharedBudgetBoundary(long elapsedTicks, bool success, int expectedAttempts, bool expectedSuccess)
		{
			for (int mode = 0; mode < 2; mode++)
			{
				var clock = new FakeTimeSource();
				var scheduler = new FakeWaitScheduler(clock);
				var waiter = new PollingWaiter(clock, scheduler);
				TimeBudget budget = TimeBudget.Start(5000, clock);
				clock.AdvanceTicks(elapsedTicks);
				Assert.AreEqual(0, budget.RemainingMilliseconds);
				int attempts = 0;
				int checks = 0;
				Func<int> operation = () =>
				{
					attempts++;
					if (!success)
					{
						clock.AdvanceTicks(2);
					}
					return 1;
				};
				Func<int, bool> predicate = value => { checks++; return success; };
				bool actual;
				if (mode == 0)
				{
					WaitResult<int> result = waiter.Wait(operation, predicate, budget, 100);
					actual = result.IsSuccess;
					if (!actual)
					{
						Assert.ThrowsExactly<InvalidOperationException>(() => { _ = result.Value; });
					}
				}
				else
				{
					actual = waiter.Wait(() => predicate(operation()), budget, 100);
				}
				Assert.AreEqual(expectedSuccess, actual);
				Assert.AreEqual(expectedAttempts, attempts);
				Assert.AreEqual(expectedAttempts, checks);
				Assert.AreEqual(0, scheduler.Events.Count);
			}
		}

		// PW-C01～C11: 単独呼出とWaitからの呼出を同じ条件で検証。
		[TestMethod]
		[DataRow(1, 0L, -1L, false, "", 0, 0L, true)]
		[DataRow(2, 2000L, -1L, false, "100", 0, 1000L, false)]
		[DataRow(3, 1000L, -1L, false, "100", 0, 1000L, true)]
		[DataRow(4, 1004L, -1L, false, "100", 0, 1000L, false)]
		[DataRow(5, 2000L, 800L, false, "100", 0, 800L, false)]
		[DataRow(6, 1500L, 1600L, false, "100", 0, 1600L, true)]
		[DataRow(7, 500L, 300L, false, "50,20", 0, 500L, true)]
		[DataRow(8, 19L, -1L, false, "1", 9, 19L, true)]
		[DataRow(9, 4L, -1L, false, "", 4, 4L, true)]
		[DataRow(10, 500L, 700L, false, "50", 0, 700L, true)]
		[DataRow(11, 4L, -1L, true, "", 2, 4L, true)]
		public void WaitBeforeRetry_SleepAndYieldPaths(int caseId, long remainingTicks, long firstSleepTicks, bool stalledYield, string sleeps, int yields, long consumed, bool expired)
		{
			for (int mode = 0; mode < 2; mode++)
			{
				var clock = new FakeTimeSource();
				var scheduler = new FakeWaitScheduler(clock);
				var waiter = new PollingWaiter(clock, scheduler);
				TimeBudget budget = TimeBudget.Start(5000, clock);
				if (firstSleepTicks >= 0)
				{
					scheduler.SleepAction = ms => clock.AdvanceTicks(scheduler.SleepRequests.Count == 1 ? firstSleepTicks : ms * 10L);
				}
				if (stalledYield)
				{
					scheduler.YieldAction = () => clock.AdvanceTicks(scheduler.YieldCount == 1 ? 0 : 4);
				}
				long start = 50000 - remainingTicks;
				if (mode == 0)
				{
					clock.AdvanceTicks(start);
					waiter.WaitBeforeRetry(budget, 100);
				}
				else
				{
					int attempts = 0;
					bool success = waiter.Wait(() =>
					{
						attempts++;
						if (attempts == 1)
						{
							clock.AdvanceTicks(start);
							return false;
						}
						return true;
					}, budget, 100);
					Assert.AreEqual(!expired, success, $"PW-C{caseId:D2}");
					Assert.AreEqual(expired ? 1 : 2, attempts);
				}
				Assert.AreEqual(sleeps, string.Join(",", scheduler.SleepRequests));
				Assert.AreEqual(yields, scheduler.YieldCount);
				Assert.AreEqual(start + consumed, clock.Timestamp);
				Assert.AreEqual(expired, budget.IsExpired);
			}
		}

		// PW-D01/D05, PW-F
		[TestMethod]
		public void Wait_IndependentAndSharedCalls()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget shared = TimeBudget.Start(5000, clock);
			Assert.IsTrue(waiter.Wait(() => { clock.AdvanceTicks(49500); return true; }, shared, 100));
			Assert.IsFalse(waiter.Wait(() => false, shared, 100));
			Assert.AreEqual(50000L, clock.Timestamp);
			for (int i = 0; i < 2; i++)
			{
				int state = 0;
				Assert.IsTrue(waiter.Wait(() => ++state == 2, 5000, 100));
				Assert.AreEqual(2, state);
			}
			CollectionAssert.AreEqual(new[] { 50, 100, 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(52000L, clock.Timestamp);
			var otherClock = new FakeTimeSource();
			var otherScheduler = new FakeWaitScheduler(otherClock);
			Assert.IsTrue(new PollingWaiter(otherClock, otherScheduler).Wait(() => true, 5000, 100));
			Assert.AreEqual(0L, otherClock.Timestamp);
			Assert.AreEqual(0, otherScheduler.Events.Count);
			Assert.AreEqual(52000L, clock.Timestamp);
		}

		// PW-D02/D06: budgetの時計を使用する。
		[TestMethod]
		public void Wait_SharedBudgetUsesItsOwnClock()
		{
			var clockA = new FakeTimeSource(1000, 999999);
			var clockB = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clockB);
			var waiter = new PollingWaiter(clockA, scheduler);
			TimeBudget budget = TimeBudget.Start(5000, clockB);
			clockB.AdvanceTicks(49500);
			int attempts = 0;
			Assert.IsFalse(waiter.Wait(() => { attempts++; return false; }, budget, 100));
			Assert.AreEqual(1, attempts);
			Assert.AreEqual(0, clockA.TimestampReadCount);
			Assert.AreEqual(50000L, clockB.Timestamp);
			CollectionAssert.AreEqual(new[] { 50 }, scheduler.SleepRequests.ToArray());
		}

		// PW-D03/D04
		[TestMethod]
		[DataRow(20000L, 30000L, 2000, false, 10)]
		[DataRow(45000L, 50000L, 0, true, 5)]
		public void Wait_ChildBudgetDoesNotExtendParent(long start, long end, int parentRemaining, bool parentExpired, int attemptsExpected)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget parent = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(start);
			TimeBudget child = parent.CreateChild(1000);
			int attempts = 0;
			Assert.IsFalse(waiter.Wait(() => { attempts++; return false; }, child, 100));
			Assert.AreEqual(attemptsExpected, attempts);
			Assert.AreEqual(attemptsExpected, scheduler.SleepRequests.Count);
			Assert.IsTrue(scheduler.SleepRequests.All(ms => ms == 100));
			Assert.IsTrue(child.IsExpired);
			Assert.AreEqual(end, clock.Timestamp);
			Assert.AreEqual(parentRemaining, parent.RemainingMilliseconds);
			Assert.AreEqual(parentExpired, parent.IsExpired);
		}

		// PW-E: 同一例外、後続処理なし、期限超過しても変換しない。
		[TestMethod]
		[DataRow("Operation", false)]
		[DataRow("Predicate", false)]
		[DataRow("Sleep", false)]
		[DataRow("Yield", false)]
		[DataRow("Operation", true)]
		[DataRow("Predicate", true)]
		[DataRow("Sleep", true)]
		[DataRow("Yield", true)]
		public void Wait_PropagatesException(string stage, bool cancellation)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			Exception expected = cancellation ? new OperationCanceledException("test") : new InvalidOperationException("test");
			int attempts = 0;
			int checks = 0;
			scheduler.SleepAction = _ => { clock.AdvanceTicks(60000); throw expected; };
			scheduler.YieldAction = () => { clock.AdvanceTicks(60000); throw expected; };
			Action run = () => waiter.Wait(() =>
			{
				attempts++;
				if (stage == "Operation")
				{
					clock.AdvanceTicks(60000);
					throw expected;
				}
				clock.AdvanceTicks(stage == "Yield" ? 49999 : 0);
				return false;
			}, value =>
			{
				checks++;
				if (stage == "Predicate")
				{
					clock.AdvanceTicks(60000);
					throw expected;
				}
				return value;
			}, 5000, 100);
			Exception actual = cancellation ? Assert.ThrowsExactly<OperationCanceledException>(run) : Assert.ThrowsExactly<InvalidOperationException>(run);
			Assert.AreSame(expected, actual);
			Assert.AreEqual(1, attempts);
			Assert.AreEqual(stage == "Operation" ? 0 : 1, checks);
			Assert.AreEqual(stage == "Sleep" ? 1 : 0, scheduler.SleepRequests.Count);
			Assert.AreEqual(stage == "Yield" ? 1 : 0, scheduler.YieldCount);
		}

		[TestMethod]
		public void Wait_BoolExceptionIsNotConvertedToTimeout()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var expected = new OperationCanceledException("test");
			Assert.AreSame(expected, Assert.ThrowsExactly<OperationCanceledException>(() => waiter.Wait(() => { clock.AdvanceTicks(60000); throw expected; }, 5000, 100)));
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		[TestMethod]
		public void Validate_NullArgumentsBeforeTrial()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			Assert.AreEqual("timeSource", Assert.ThrowsExactly<ArgumentNullException>(() => new PollingWaiter(null!, scheduler)).ParamName);
			Assert.AreEqual("scheduler", Assert.ThrowsExactly<ArgumentNullException>(() => new PollingWaiter(clock, null!)).ParamName);
			Func<int> operation = () => throw new InvalidOperationException("Unexpected operation.");
			Func<int, bool> predicate = _ => throw new InvalidOperationException("Unexpected predicate.");
			Func<bool> check = () => throw new InvalidOperationException("Unexpected check.");
			Assert.AreEqual("operation", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait<int>(null!, predicate, 5000, 100)).ParamName);
			Assert.AreEqual("isCompleted", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(operation, null!, 5000, 100)).ParamName);
			Assert.AreEqual("isCompleted", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(null!, 5000, 100)).ParamName);
			Assert.AreEqual(0, clock.TimestampReadCount);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(50000);
			Assert.AreEqual("operation", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait<int>(null!, predicate, budget, 100)).ParamName);
			Assert.AreEqual("isCompleted", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(operation, null!, budget, 100)).ParamName);
			Assert.AreEqual("isCompleted", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(null!, budget, 100)).ParamName);
			Assert.AreEqual("budget", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(operation, predicate, null!, 100)).ParamName);
			Assert.AreEqual("budget", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.Wait(check, null!, 100)).ParamName);
			Assert.AreEqual("budget", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitBeforeRetry(null!, 100)).ParamName);
			Assert.AreEqual(1, clock.TimestampReadCount);
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		[TestMethod]
		[DataRow(0)]
		[DataRow(-1)]
		[DataRow(int.MinValue)]
		public void Validate_NonPositiveArgumentsBeforeTrial(int invalid)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			Func<int> operation = () => throw new InvalidOperationException("Unexpected operation.");
			Func<int, bool> predicate = _ => throw new InvalidOperationException("Unexpected predicate.");
			Func<bool> check = () => throw new InvalidOperationException("Unexpected check.");
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(operation, predicate, invalid, 100)).ParamName);
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(check, invalid, 100)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(operation, predicate, 5000, invalid)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(check, 5000, invalid)).ParamName);
			Assert.AreEqual(0, clock.TimestampReadCount);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			clock.AdvanceTicks(50000);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(operation, predicate, budget, invalid)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.Wait(check, budget, invalid)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitBeforeRetry(budget, invalid)).ParamName);
			Assert.AreEqual(1, clock.TimestampReadCount);
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		[TestMethod]
		public void Wait_BudgetCreationOverflowIsPropagated()
		{
			var clock = new FakeTimeSource(1000, long.MaxValue - 10);
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			Assert.ThrowsExactly<OverflowException>(() => waiter.Wait(() => throw new InvalidOperationException("Unexpected check."), 20, 100));
			Assert.AreEqual(0, scheduler.Events.Count);
		}
	}
}
