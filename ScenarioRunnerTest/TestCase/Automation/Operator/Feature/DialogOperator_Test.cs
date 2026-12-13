using FlaUI.Core.AutomationElements;
using FlaUI.UIA2;
using ScenarioRunner.Automation;
using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Operator.Feature
{
	[TestClass]
	public class DialogOperator_Test
	{
		// MB-A01/A04: the desktop wrapper is a reference token, not a real MessageBox.
		[TestMethod]
		[DoNotParallelize]
		[DataRow(1, 0L)]
		[DataRow(3, 0L)]
		[DataRow(1, 18000L)]
		[DataRow(2, 18000L)]
		public void WaitForMessageBox_ReturnsSameSuccessfulObservation(int successAttempt, long successTicks)
		{
			using var automation = new UIA2Automation();
			Window expected = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(expected);
			AutomationElement[] expectedButtons = { expected };
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int attempts = 0;

			bool completed = DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				attempts++;
				if (attempts != successAttempt)
				{
					dialog = null!;
					buttons = null!;
					return false;
				}
				clock.AdvanceTicks(successTicks);
				dialog = expected;
				buttons = expectedButtons;
				return true;
			}, TimeBudget.Start(1000, clock), waiter, out Window actual, out AutomationElement[] actualButtons);

			Assert.IsTrue(completed);
			Assert.AreSame(expected, actual);
			Assert.AreSame(expectedButtons, actualButtons);
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			Assert.AreEqual((successAttempt - 1) * 1000L + successTicks, clock.Timestamp);
		}

		// MB-A02/A03/A05/A06: no trial at or after the deadline.
		[TestMethod]
		[DataRow(9500L, false, 50, 0)]
		[DataRow(10000L, false, 0, 0)]
		[DataRow(18000L, false, 0, 0)]
		[DataRow(0L, true, 0, 0)]
		[DataRow(9996L, false, 0, 4)]
		public void WaitForMessageBox_MissOrExpiredBudgetReturnsFalseAndNull(long searchTicks, bool expired, int sleepMs, int yields)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(1000, clock);
			if (expired)
			{
				clock.AdvanceTicks(10000);
			}
			int attempts = 0;

			bool completed = DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				attempts++;
				dialog = null!;
				buttons = null!;
				clock.AdvanceTicks(searchTicks);
				return false;
			}, budget, waiter, out Window actual, out AutomationElement[] actualButtons);

			Assert.IsFalse(completed);
			Assert.IsNull(actual);
			Assert.IsNull(actualButtons);
			Assert.AreEqual(expired ? 0 : 1, attempts);
			CollectionAssert.AreEqual(sleepMs == 0 ? Array.Empty<int>() : new[] { sleepMs }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(yields, scheduler.YieldCount);
			Assert.AreEqual(Math.Max(10000L, searchTicks), clock.Timestamp);
			Assert.IsTrue(budget.IsExpired);
		}

		// MB-A06: a short wait drains the remainder without admitting a new trial.
		[TestMethod]
		[DataRow("ShortEarly")]
		[DataRow("ShortOversleep")]
		[DataRow("FullEarly")]
		[DataRow("FullOversleep")]
		public void WaitForMessageBox_HandlesEarlyAndLateSleepReturn(string mode)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(1000, clock);
			int attempts = 0;
			bool shortEarly = mode == "ShortEarly";
			bool shortOversleep = mode == "ShortOversleep";
			bool fullEarly = mode == "FullEarly";
			scheduler.SleepAction = milliseconds => clock.AdvanceTicks(shortEarly
				? (scheduler.SleepRequests.Count == 1 ? 300L : milliseconds * 10L)
				: (shortOversleep ? 600L : (fullEarly ? 800L : 1600L)));

			bool completed = DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				attempts++;
				dialog = null!;
				buttons = null!;
				clock.AdvanceTicks(attempts == 1 ? (shortEarly ? 9491L : (shortOversleep ? 9500L : 8500L)) : 700L);
				return false;
			}, budget, waiter, out Window actual, out AutomationElement[] actualButtons);

			Assert.IsFalse(completed);
			Assert.IsNull(actual);
			Assert.IsNull(actualButtons);
			Assert.AreEqual(fullEarly ? 2 : 1, attempts);
			CollectionAssert.AreEqual(shortEarly ? new[] { 50, 20 } : new[] { shortOversleep ? 50 : 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(shortEarly ? 9 : 0, scheduler.YieldCount);
			Assert.AreEqual(shortOversleep || mode == "FullOversleep" ? 10100L : 10000L, clock.Timestamp);
			Assert.IsTrue(budget.IsExpired);
		}

		// MB-A07: exceptions are not converted to a normal miss.
		[TestMethod]
		[DataRow("Search")]
		[DataRow("Sleep")]
		[DataRow("Yield")]
		public void WaitForMessageBox_PropagatesOriginalException(string phase)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var expected = new InvalidOperationException(phase + " failed");
			int attempts = 0;
			scheduler.SleepAction = _ => throw expected;
			scheduler.YieldAction = () => throw expected;
			Window actual = null!;
			AutomationElement[] actualButtons = Array.Empty<AutomationElement>();

			var error = Assert.ThrowsExactly<InvalidOperationException>(() => DialogOperator.WaitForMessageBox(
				(out Window dialog, out AutomationElement[] buttons) =>
				{
					attempts++;
					dialog = null!;
					buttons = null!;
					if (phase == "Search")
					{
						clock.AdvanceTicks(18000);
						throw expected;
					}
					clock.AdvanceTicks(phase == "Yield" ? 9996 : 9500);
					return false;
				}, TimeBudget.Start(1000, clock), waiter, out actual, out actualButtons));

			Assert.AreSame(expected, error);
			Assert.IsNull(actual);
			Assert.IsNull(actualButtons);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(phase == "Sleep" ? new[] { 50 } : Array.Empty<int>(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(phase == "Yield" ? 1 : 0, scheduler.YieldCount);
		}

		// MB-A05/A08: only successful observations may be exposed to the caller.
		[TestMethod]
		[DoNotParallelize]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForMessageBox_FalseClearsCallerOutputs(bool expired)
		{
			using var automation = new UIA2Automation();
			Window previous = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(previous);
			AutomationElement[] previousButtons = { previous };
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(1000, clock);
			if (expired)
			{
				clock.AdvanceTicks(10000);
			}
			Window actual = previous;
			AutomationElement[] actualButtons = previousButtons;
			int attempts = 0;

			bool completed = DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				attempts++;
				// Even a failed delegate that supplies non-null values must not publish them.
				dialog = previous;
				buttons = previousButtons;
				clock.AdvanceTicks(10000);
				return false;
			}, budget, waiter, out actual, out actualButtons);

			Assert.IsFalse(completed);
			Assert.IsNull(actual);
			Assert.IsNull(actualButtons);
			Assert.AreEqual(expired ? 0 : 1, attempts);
			Assert.AreEqual(0, scheduler.Events.Count);
		}

		// MB-A08: successive dedicated waits have no shared observation state.
		[TestMethod]
		[DoNotParallelize]
		public void WaitForMessageBox_SuccessiveWaitsDoNotReusePreviousResult()
		{
			using var automation = new UIA2Automation();
			Window expected = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(expected);
			AutomationElement[] expectedButtons = { expected };
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget firstBudget = TimeBudget.Start(1000, clock);

			Assert.IsTrue(DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				clock.AdvanceTicks(18000);
				dialog = expected;
				buttons = expectedButtons;
				return true;
			}, firstBudget, waiter, out Window actual, out AutomationElement[] actualButtons));
			Assert.AreSame(expected, actual);
			Assert.AreSame(expectedButtons, actualButtons);
			Assert.IsTrue(firstBudget.IsExpired);

			TimeBudget secondBudget = TimeBudget.Start(1000, clock);
			int attempts = 0;
			Assert.IsFalse(DialogOperator.WaitForMessageBox((out Window dialog, out AutomationElement[] buttons) =>
			{
				attempts++;
				clock.AdvanceTicks(9500);
				dialog = null!;
				buttons = null!;
				return false;
			}, secondBudget, waiter, out actual, out actualButtons));
			Assert.IsNull(actual);
			Assert.IsNull(actualButtons);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(new[] { 50 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			Assert.AreEqual(28000L, clock.Timestamp);
			Assert.IsTrue(secondBudget.IsExpired);
		}

		// MB-E01: public validation still precedes cache and UI access.
		[TestMethod]
		public void CheckMessage_RetainsPublicArgumentContracts()
		{
			var dialogOperator = new DialogOperator();
			using var session = new GuiSession(null!, null!);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => dialogOperator.CheckMessage(null!, null!)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => dialogOperator.CheckMessage(null!, "message")).ParamName);
			foreach (string message in new[] { null!, "", " \t" })
			{
				var error = Assert.ThrowsExactly<ArgumentException>(() => dialogOperator.CheckMessage(session, message));
				Assert.AreEqual("expectedMessage", error.ParamName);
				StringAssert.Contains(error.Message, "Expected dialog message is empty.");
			}
		}
	}
}
