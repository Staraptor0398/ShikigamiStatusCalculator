using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Execution;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Waiter
{
	[TestClass]
	public class ShikigamiDataWaiter_Test
	{
		private static readonly DateTime mInitialWriteTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		// AR-01
		[TestMethod]
		public void WaitForAutoRepair_RequiresBaselineAndThreeStableObservations()
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			new ShikigamiDataWaiter().WaitForAutoRepair(context, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			assertSleeps(scheduler, 3);
		}

		// AR-02: change exactly one state component after three observations.
		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void WaitForAutoRepair_ChangedFileStateRestartsStability(bool changeLength)
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			string path = context.ShikigamiDataFilePath;
			DateTime originalTime = File.GetLastWriteTimeUtc(path);
			long originalLength = new FileInfo(path).Length;
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = milliseconds =>
			{
				if (scheduler.SleepRequests.Count == 3)
				{
					if (changeLength)
					{
						File.WriteAllText(path, "longer contents");
						File.SetLastWriteTimeUtc(path, originalTime);
						Assert.AreEqual(originalTime, File.GetLastWriteTimeUtc(path));
						Assert.AreNotEqual(originalLength, new FileInfo(path).Length);
					}
					else
					{
						File.SetLastWriteTimeUtc(path, originalTime.AddMinutes(2));
						Assert.AreNotEqual(originalTime, File.GetLastWriteTimeUtc(path));
						Assert.AreEqual(originalLength, new FileInfo(path).Length);
					}
				}
				clock.AdvanceTicks(milliseconds * 10L);
			};
			new ShikigamiDataWaiter().WaitForAutoRepair(context, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			assertSleeps(scheduler, 6);
		}

		// AR-03: restore the original file state so only a reset can require four more observations.
		[TestMethod]
		[DataRow("BrokenMissing")]
		[DataRow("DataMissing")]
		[DataRow("Empty")]
		[DataRow("Locked")]
		public void WaitForAutoRepair_UnavailableObservationResetsState(string condition)
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			string path = context.ShikigamiDataFilePath;
			string brokenPath = context.ShikigamiBrokenDataFilePath;
			byte[] originalBytes = File.ReadAllBytes(path);
			DateTime originalTime = File.GetLastWriteTimeUtc(path);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			FileStream? lockedFile = null;
			try
			{
				scheduler.SleepAction = milliseconds =>
				{
					if (scheduler.SleepRequests.Count == 3)
					{
						switch (condition)
						{
							case "BrokenMissing": File.Delete(brokenPath); break;
							case "DataMissing": File.Delete(path); break;
							case "Empty": File.WriteAllBytes(path, Array.Empty<byte>()); break;
							case "Locked": lockedFile = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); break;
							default: throw new ArgumentException(condition);
						}
					}
					else if (scheduler.SleepRequests.Count == 4)
					{
						lockedFile?.Dispose();
						lockedFile = null;
						if (condition == "BrokenMissing")
						{
							File.WriteAllText(brokenPath, "broken");
						}
						else if (condition == "DataMissing" || condition == "Empty")
						{
							File.WriteAllBytes(path, originalBytes);
							File.SetLastWriteTimeUtc(path, originalTime);
						}
						Assert.AreEqual(originalTime, File.GetLastWriteTimeUtc(path));
						CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(path));
					}
					clock.AdvanceTicks(milliseconds * 10L);
				};
				new ShikigamiDataWaiter().WaitForAutoRepair(context, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
				assertSleeps(scheduler, 7);
			}
			finally
			{
				lockedFile?.Dispose();
			}
		}

		// AR-04: three observations are insufficient; expired budget admits no trial.
		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForAutoRepair_InsufficientObservationsOrExpiredBudgetTimesOut(bool expired)
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(expired ? 5000 : 300, clock);
			if (expired)
			{
				clock.AdvanceTicks(50000);
			}
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new ShikigamiDataWaiter().WaitForAutoRepair(context, budget, new PollingWaiter(clock, scheduler)));
			Assert.AreEqual("Shikigami auto repair was not completed within the timeout.", error.Message);
			assertSleeps(scheduler, expired ? 0 : 3);
		}

		[TestMethod]
		public void WaitForAutoRepair_FourthObservationCanStartWithSubMillisecondRemaining()
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = milliseconds => clock.AdvanceTicks(scheduler.SleepRequests.Count == 3 ? 49999 - clock.Timestamp : milliseconds * 10L);
			new ShikigamiDataWaiter().WaitForAutoRepair(context, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			assertSleeps(scheduler, 3);
			Assert.AreEqual(49999L, clock.Timestamp);
		}

		// AR-04
		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void WaitForAutoRepair_FourthObservationCrossesDeadline(bool success)
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);

			var clock = new FakeTimeSource();
			var timeSource = new DeadlineCrossingTimeSource(clock);
			var scheduler = new FakeWaitScheduler(clock);

			scheduler.SleepAction = milliseconds =>
			{
				if (scheduler.SleepRequests.Count == 3)
				{
					if (!success)
					{
						File.Delete(context.ShikigamiBrokenDataFilePath);
					}

					clock.AdvanceTicks(49999L - clock.Timestamp);
				}
				else
				{
					clock.AdvanceTicks(milliseconds * 10L);
				}
			};

			TimeBudget budget = TimeBudget.Start(5000, timeSource);
			var pollingWaiter = new PollingWaiter(timeSource, scheduler);
			var waiter = new ShikigamiDataWaiter();

			if (success)
			{
				waiter.WaitForAutoRepair(context, budget, pollingWaiter);
			}
			else
			{
				var error = Assert.ThrowsExactly<InvalidOperationException>(
					() => waiter.WaitForAutoRepair(context, budget, pollingWaiter));

				Assert.AreEqual(
					"Shikigami auto repair was not completed within the timeout.",
					error.Message);
			}

			assertSleeps(scheduler, 3);

			Assert.AreEqual(1, timeSource.BoundaryReadCount);
			Assert.AreEqual(50010L, clock.Timestamp);
			Assert.AreEqual(5001L, budget.ElapsedMilliseconds);
			Assert.AreEqual(0, budget.RemainingMilliseconds);
			Assert.IsTrue(budget.IsExpired);
		}

		// AR-05
		[TestMethod]
		public void WaitForAutoRepair_RepeatedWaitStartsWithFreshState()
		{
			using var directory = new TemporaryDirectory();
			ScenarioExecutionContext context = createContext(directory);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var pollingWaiter = new PollingWaiter(clock, scheduler);
			var waiter = new ShikigamiDataWaiter();
			waiter.WaitForAutoRepair(context, TimeBudget.Start(5000, clock), pollingWaiter);
			assertSleeps(scheduler, 3);
			waiter.WaitForAutoRepair(context, TimeBudget.Start(5000, clock), pollingWaiter);
			assertSleeps(scheduler, 6);
		}

		// AR-06
		[TestMethod]
		public void WaitForAutoRepair_NullContextRetainsArgumentContract()
		{
			var error = Assert.ThrowsExactly<ArgumentNullException>(() => new ShikigamiDataWaiter().WaitForAutoRepair(null!));
			Assert.AreEqual("context", error.ParamName);
		}

		[TestMethod]
		[DataRow("")]
		[DataRow("   ")]
		public void WaitForAutoRepair_EmptyDataPathRetainsArgumentContract(string path)
		{
			var context = new ScenarioExecutionContext("Test.scenario", "Gui.exe", new ScenarioExecutionOptions(false), default!, CancellationToken.None)
			{
				ShikigamiDataFilePath = path
			};
			var error = Assert.ThrowsExactly<ArgumentException>(() => new ShikigamiDataWaiter().WaitForAutoRepair(context));
			Assert.AreEqual("ShikigamiDataFilePath", error.ParamName);
		}

		private static ScenarioExecutionContext createContext(TemporaryDirectory directory)
		{
			var context = new ScenarioExecutionContext("Test.scenario", "Gui.exe", new ScenarioExecutionOptions(false), default!, CancellationToken.None)
			{
				ShikigamiDataFilePath = Path.Combine(directory.Path, "ShikigamiData.csv"),
				ShikigamiBrokenDataFilePath = Path.Combine(directory.Path, "ShikigamiData.broken.csv")
			};
			File.WriteAllText(context.ShikigamiDataFilePath, "data");
			File.SetLastWriteTimeUtc(context.ShikigamiDataFilePath, mInitialWriteTime);
			File.WriteAllText(context.ShikigamiBrokenDataFilePath, "broken");
			return context;
		}

		private static void assertSleeps(FakeWaitScheduler scheduler, int count)
		{
			CollectionAssert.AreEqual(Enumerable.Repeat(100, count).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		private sealed class DeadlineCrossingTimeSource : ITimeSource
		{
			private readonly FakeTimeSource mClock;

			internal DeadlineCrossingTimeSource(FakeTimeSource clock)
			{
				mClock = clock;
			}

			public long Frequency => mClock.Frequency;

			internal int BoundaryReadCount { get; private set; }

			public long GetTimestamp()
			{
				long timestamp = mClock.GetTimestamp();

				if (timestamp == 49999L)
				{
					BoundaryReadCount++;
					mClock.AdvanceTicks(11);
				}

				return timestamp;
			}
		}
	}
}
