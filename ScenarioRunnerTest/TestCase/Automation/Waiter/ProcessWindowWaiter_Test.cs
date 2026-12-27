using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA2;
using ScenarioRunner.Automation;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Log;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil;
using ScenarioRunnerTest.TestUtil.Waiting;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading;
using Forms = System.Windows.Forms;

namespace ScenarioRunnerTest.TestCase.Automation.Waiter
{
	[TestClass]
	public class ProcessWindowWaiter_Test
	{
		// PWW-A01/A04, C02: the desktop wrapper is only a reference token.
		// Serialize UIA2 setup, as in WindowWaiter_Test.
		[TestMethod]
		[DoNotParallelize]
		[DataRow(true, 1, false)]
		[DataRow(true, 3, false)]
		[DataRow(true, 1, true)]
		[DataRow(false, 1, false)]
		[DataRow(false, 3, false)]
		[DataRow(false, 1, true)]
		public void Wait_ReturnsSameObservedWindow(bool hasOwner, int successAttempt, bool late)
		{
			using var automation = new UIA2Automation();
			Window expected = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(expected);
			using var log = new TestLog();
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int attempts = 0;

			Window actual = wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				if (attempts != successAttempt)
				{
					return null!;
				}
				if (late)
				{
					clock.AdvanceTicks(60000);
				}
				return expected;
			}, TimeBudget.Start(5000, clock), 5000, 100, clock, scheduler);

			Assert.AreSame(expected, actual);
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			assertParentTiming(log, hasOwner, "PASS", attempts, noSearch: false, noSleep: successAttempt == 1);

			if (hasOwner)
			{
				log.CaptureEvidence(
					late
						? "PWW-LateSuccess"
						: $"PWW-Success-{successAttempt}");
			}
		}

		// PWW-A02/A03/A05/A06: deadline, reduced sleep and fractional remainder.
		[TestMethod]
		[DataRow(true, 49500L, false, 50, 0)]
		[DataRow(true, 50000L, false, 0, 0)]
		[DataRow(true, 60000L, false, 0, 0)]
		[DataRow(true, 0L, true, 0, 0)]
		[DataRow(true, 49996L, false, 0, 4)]
		[DataRow(false, 49500L, false, 50, 0)]
		[DataRow(false, 50000L, false, 0, 0)]
		[DataRow(false, 60000L, false, 0, 0)]
		[DataRow(false, 0L, true, 0, 0)]
		[DataRow(false, 49996L, false, 0, 4)]
		public void Wait_StopsAtDeadlineWithoutAdditionalSearch(bool hasOwner, long searchTicks, bool expired, int sleepMs, int yields)
		{
			using var log = new TestLog();
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired)
			{
				clock.AdvanceTicks(50000);
			}
			int attempts = 0;

			var error = Assert.ThrowsExactly<InvalidOperationException>(() => wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				clock.AdvanceTicks(searchTicks);
				return null!;
			}, budget, 5000, 100, clock, scheduler));

			Assert.AreEqual("Process window was not found within 5000 ms.", error.Message);
			Assert.AreEqual(expired ? 0 : 1, attempts);
			CollectionAssert.AreEqual(sleepMs == 0 ? Array.Empty<int>() : new[] { sleepMs }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(yields, scheduler.YieldCount);
			Assert.IsTrue(budget.IsExpired);
			assertParentTiming(log, hasOwner, "FAIL", attempts, noSearch: expired, noSleep: sleepMs == 0);

			if (hasOwner)
			{
				if (expired)
				{
					log.CaptureEvidence("PWW-ZeroAttempt");
				}
				else if (searchTicks == 50000L)
				{
					log.CaptureEvidence("PWW-Failure");
				}
			}
		}

		// PWW-A06: normal early return allows a trial; short path does not.
		[TestMethod]
		[DataRow(true, "Early")]
		[DataRow(true, "Oversleep")]
		[DataRow(true, "ShortEarly")]
		[DataRow(false, "Early")]
		[DataRow(false, "Oversleep")]
		[DataRow(false, "ShortEarly")]
		public void Wait_HandlesEarlyAndLateSleepReturn(bool hasOwner, string mode)
		{
			using var log = new TestLog();
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			bool shortPath = mode == "ShortEarly";
			bool early = mode == "Early";
			int attempts = 0;
			scheduler.SleepAction = milliseconds => clock.AdvanceTicks(shortPath
				? (scheduler.SleepRequests.Count == 1 ? 300L : milliseconds * 10L)
				: (early ? 800L : 1600L));

			var error = Assert.ThrowsExactly<InvalidOperationException>(() => wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				clock.AdvanceTicks(attempts == 1 ? (shortPath ? 49491L : 48500L) : 700L);
				return null!;
			}, budget, 5000, 100, clock, scheduler));

			Assert.AreEqual("Process window was not found within 5000 ms.", error.Message);
			Assert.AreEqual(early ? 2 : 1, attempts);
			CollectionAssert.AreEqual(shortPath ? new[] { 50, 20 } : new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(shortPath ? 9 : 0, scheduler.YieldCount);
			Assert.AreEqual(mode == "Oversleep" ? 50100L : 50000L, clock.Timestamp);
			Assert.IsTrue(budget.IsExpired);
			assertParentTiming(log, hasOwner, "FAIL", attempts);
		}

		[TestMethod]
		public void OwnedWait_ReportsActualSleepDuration()
		{
			using var log = new TestLog();

			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);

			long observedSleepMs = 0;
			long observedYieldMs = 0;
			long observedSearchMs = 0;

			int attempts = 0;

			scheduler.SleepAction = ms =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(25);

				stopwatch.Stop();

				observedSleepMs += stopwatch.ElapsedMilliseconds;

				clock.AdvanceTicks(ms * 10L);
			};

			scheduler.YieldAction = () =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(40);

				stopwatch.Stop();

				observedYieldMs += stopwatch.ElapsedMilliseconds;

				clock.AdvanceTicks(9);
			};

			var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
				wait(
					new ProcessWindowWaiter(log.Logger),
					true,
					() =>
					{
						attempts++;

						var stopwatch = Stopwatch.StartNew();

						Thread.Sleep(20);

						stopwatch.Stop();

						observedSearchMs += stopwatch.ElapsedMilliseconds;

						clock.AdvanceTicks(attempts == 1 ? 48000L : 491L);

						return null!;
					},
					TimeBudget.Start(5000, clock),
					5000,
					100,
					clock,
					scheduler));

			Assert.AreEqual(
				"Process window was not found within 5000 ms.",
				error.Message);

			Assert.AreEqual(2, attempts);

			CollectionAssert.AreEqual(
				new[] { 100, 50 },
				scheduler.SleepRequests.ToArray());

			Assert.AreEqual(1, scheduler.YieldCount);
			Assert.AreEqual(50000L, clock.Timestamp);

			assertParentTiming(log, true, "FAIL", 2);

			string line = log.Lines.Single(x =>
				x.Contains("[Timing] ProcessWindowWaiter.WaitForProcessWindow "));

			long totalMs = readTimingValue("TotalMs");
			long searchMs = readTimingValue("SearchMs");
			long sleepMs = readTimingValue("SleepMs");

			Assert.IsTrue(observedSleepMs > 0);
			Assert.IsTrue(observedYieldMs > 0);
			Assert.IsTrue(searchMs >= observedSearchMs);
			Assert.IsTrue(sleepMs >= observedSleepMs);
			Assert.IsTrue(totalMs - searchMs - sleepMs >= observedYieldMs);

			Console.WriteLine(line);
			Console.WriteLine($"ObservedSleepMs={observedSleepMs}");
			Console.WriteLine($"ObservedYieldMs={observedYieldMs}");
			Console.WriteLine($"ObservedSearchMs={observedSearchMs}");

			log.CaptureEvidence("PWW-MeasuredFailure");

			long readTimingValue(string name)
			{
				return long.Parse(
					Regex.Match(line, $@"\b{name}=(\d+)").Groups[1].Value,
					CultureInfo.InvariantCulture);
			}
		}

		// PWW-A07/C02: original exceptions survive both wait paths and final logging.
		[TestMethod]
		[DataRow(true, "Search")]
		[DataRow(true, "Sleep")]
		[DataRow(true, "Yield")]
		[DataRow(false, "Search")]
		[DataRow(false, "Sleep")]
		[DataRow(false, "Yield")]
		public void Wait_PropagatesOriginalException(bool hasOwner, string phase)
		{
			using var log = new TestLog();
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var expected = new OperationCanceledException("original " + phase);
			int attempts = 0;
			long observedSleepMs = 0;
			long observedYieldMs = 0;

			scheduler.SleepAction = _ =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(25);

				stopwatch.Stop();

				observedSleepMs = stopwatch.ElapsedMilliseconds;

				clock.AdvanceTicks(400);

				throw expected;
			};

			scheduler.YieldAction = () =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(25);

				stopwatch.Stop();

				observedYieldMs = stopwatch.ElapsedMilliseconds;

				clock.AdvanceTicks(1);

				throw expected;
			};

			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				if (phase == "Search")
				{
					clock.AdvanceTicks(60000);
					throw expected;
				}
				if (phase == "Yield")
				{
					clock.AdvanceTicks(49996);
				}
				return null!;
			}, TimeBudget.Start(5000, clock), 5000, 100, clock, scheduler));

			Assert.AreSame(expected, actual);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(phase == "Sleep" ? new[] { 100 } : Array.Empty<int>(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(phase == "Yield" ? 1 : 0, scheduler.YieldCount);
			assertParentTiming(log, hasOwner, "FAIL", 1, noSleep: phase != "Sleep");

			if (hasOwner)
			{
				string line = log.Lines.Single(x =>
					x.Contains("[Timing] ProcessWindowWaiter.WaitForProcessWindow "));

				long totalMs = readTimingValue("TotalMs");
				long searchMs = readTimingValue("SearchMs");
				long sleepMs = readTimingValue("SleepMs");

				if (phase == "Sleep")
				{
					Assert.IsTrue(observedSleepMs > 0);
					Assert.IsTrue(sleepMs >= observedSleepMs);
				}

				if (phase == "Yield")
				{
					Assert.IsTrue(observedYieldMs > 0);
					Assert.AreEqual(0L, sleepMs);
					Assert.IsTrue(totalMs - searchMs >= observedYieldMs);
				}

				Console.WriteLine(line);
				Console.WriteLine($"ObservedSleepMs={observedSleepMs}");
				Console.WriteLine($"ObservedYieldMs={observedYieldMs}");

				long readTimingValue(string name)
				{
					return long.Parse(
						Regex.Match(line, $@"\b{name}=(\d+)").Groups[1].Value,
						CultureInfo.InvariantCulture);
				}
			}
		}

		// PWW-A08: caller-specified timeout/interval and per-wait counters.
		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void Wait_UsesIndependentBudgetsAndCounters(bool hasOwner)
		{
			using var log = new TestLog();
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int attempts = 0;

			var first = Assert.ThrowsExactly<InvalidOperationException>(() => wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				clock.AdvanceTicks(2000);
				return null!;
			}, TimeBudget.Start(250, clock), 250, 70, clock, scheduler));
			Assert.AreEqual("Process window was not found within 250 ms.", first.Message);
			Assert.AreEqual(1, attempts);
			assertParentTiming(log, hasOwner, "FAIL", 1);
			Assert.AreEqual(2500L, clock.Timestamp);

			log.Lines.Clear();
			attempts = 0;
			var second = Assert.ThrowsExactly<InvalidOperationException>(() => wait(processWaiter, hasOwner, () =>
			{
				attempts++;
				return null!;
			}, TimeBudget.Start(170, clock), 170, 60, clock, scheduler));
			Assert.AreEqual("Process window was not found within 170 ms.", second.Message);
			Assert.AreEqual(3, attempts);
			CollectionAssert.AreEqual(new[] { 50, 60, 60, 50 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(4200L, clock.Timestamp);
			assertParentTiming(log, hasOwner, "FAIL", 3);

			// Third call performs no sleep and must not inherit the previous accumulation.
			log.Lines.Clear();
			var budget = TimeBudget.Start(10, clock);
			clock.AdvanceTicks(100);
			Assert.ThrowsExactly<InvalidOperationException>(() => wait(processWaiter, hasOwner,
				() => throw new AssertFailedException("Search must not run"), budget, 10, 1, clock, scheduler));
			assertParentTiming(log, hasOwner, "FAIL", 0, noSearch: true, noSleep: true);
		}

		// PWW-C02: check actual parent output order against a marker written during the delegate.
		[TestMethod]
		public void OwnedWait_WritesParentAfterSearchReturns()
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			Assert.ThrowsExactly<InvalidOperationException>(() => processWaiter.WaitForOwnedProcessWindow(() =>
			{
				log.Logger.Write("Search marker");
				clock.AdvanceTicks(50000);
				return null!;
			}, TimeBudget.Start(5000, clock), 5000, 100, clock, scheduler));
			Assert.AreEqual(2, log.Lines.Count);
			StringAssert.EndsWith(log.Lines[0], "Search marker");
			StringAssert.Contains(log.Lines[1], "[Timing] ProcessWindowWaiter.WaitForProcessWindow ");
			assertParentTiming(log, true, "FAIL", 1, noSleep: true);
		}

		// D15: partial construction failure must not hide the original exception.
		[TestMethod]
		[DataRow(true, "inner")]
		[DataRow(false, "timeSource")]
		public void OwnedWait_SetupFailureRetainsOriginalExceptionAndZeroCounters(bool nullScheduler, string parameter)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var processWaiter = new ProcessWindowWaiter(log.Logger);
			var error = Assert.ThrowsExactly<ArgumentNullException>(() => processWaiter.WaitForOwnedProcessWindow(
				() => throw new AssertFailedException("Search must not run"), TimeBudget.Start(5000, clock), 5000, 100,
				nullScheduler ? clock : null!, nullScheduler ? null! : scheduler));
			Assert.AreEqual(parameter, error.ParamName);
			Assert.AreEqual(0, scheduler.Events.Count);
			assertParentTiming(log, true, "FAIL", 0, noSearch: true, noSleep: true);
		}

		// PWW-C04: uninitialized/disposed logger and event failure are non-fatal.
		[TestMethod]
		[DataRow("None")]
		[DataRow("Disposed")]
		[DataRow("Event")]
		public void OwnedWait_LoggerFailureDoesNotReplaceSearchException(string mode)
		{
			using var log = new TestLog();
			if (mode == "Disposed")
			{
				log.Logger.Dispose();
			}
			else if (mode == "Event")
			{
				log.Logger.LogWritten += _ => throw new IOException("test log subscriber failure");
			}
			var processWaiter = mode == "None" ? new ProcessWindowWaiter() : new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var expected = new OperationCanceledException("search");
			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => processWaiter.WaitForOwnedProcessWindow(() => throw expected,
				TimeBudget.Start(5000, clock), 5000, 100, clock, scheduler));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.Events.Count);
			if (mode == "Event")
			{
				assertParentTiming(log, true, "FAIL", 1, noSleep: true);
			}
			else
			{
				Assert.AreEqual(0, log.Lines.Count);
			}
		}

		[TestMethod]
		[DoNotParallelize]
		[DataRow("None")]
		[DataRow("Disposed")]
		[DataRow("Event")]
		public void OwnedWait_LoggerFailureDoesNotReplaceSuccess(string mode)
		{
			using var automation = new UIA2Automation();
			Window expected = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(expected);
			using var log = new TestLog();
			if (mode == "Disposed")
			{
				log.Logger.Dispose();
			}
			else if (mode == "Event")
			{
				log.Logger.LogWritten += _ => throw new IOException("test log subscriber failure");
			}
			var processWaiter = mode == "None" ? new ProcessWindowWaiter() : new ProcessWindowWaiter(log.Logger);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			Window actual = processWaiter.WaitForOwnedProcessWindow(() => expected,
				TimeBudget.Start(5000, clock), 5000, 100, clock, scheduler);
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.Events.Count);
			if (mode == "Event")
			{
				assertParentTiming(log, true, "PASS", 1, noSleep: true);
			}
			else
			{
				Assert.AreEqual(0, log.Lines.Count);
			}
		}

		// PWW-C01: no real session/window acquisition on invalid arguments.
		[TestMethod]
		public void PublicArgumentContracts_NullAndAutomationIdValidationOrder()
		{
			var waiter = new ProcessWindowWaiter();
			using var session = new GuiSession(null!, null!);
			Func<AutomationElement, bool> predicate = _ => true;
			Assert.AreEqual("logger", Assert.ThrowsExactly<ArgumentNullException>(() => new ProcessWindowWaiter(null!)).ParamName);
			Assert.AreEqual("automationId", Assert.ThrowsExactly<ArgumentException>(() => waiter.WaitForProcessWindow(null!, null!, null!, " ")).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(null!, null!, null!, "id")).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(null!, null!, null!, 0, 0)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(null!, null!, null!)).ParamName);
			Assert.AreEqual("owner", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(session, null!, null!, 0, 0)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(null!, predicate)).ParamName);
			Assert.AreEqual("predicate", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(session, (Func<AutomationElement, bool>)null!, 0, 0)).ParamName);
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForProcessWindow(session, predicate, 0, 0)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForProcessWindow(session, predicate, 5000, 0)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.FindProcessWindow(null!, predicate)).ParamName);
			Assert.AreEqual("predicate", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.FindProcessWindow(session, (Func<AutomationElement, bool>)null!)).ParamName);
			Assert.AreEqual("owner", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.FindProcessWindow(session, null!, predicate)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.FindProcessWindow(null!, null!, null!, "id")).ParamName);
		}

		[TestMethod]
		[DoNotParallelize]
		public void PublicArgumentContracts_OwnerValidationPrecedesTimeValidation()
		{
			using var automation = new UIA2Automation();
			Window owner = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(owner);
			using var session = new GuiSession(null!, null!);
			var waiter = new ProcessWindowWaiter();
			Func<AutomationElement, bool> predicate = _ => true;
			Assert.AreEqual("predicate", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForProcessWindow(session, owner, null!, 0, 0)).ParamName);
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForProcessWindow(session, owner, predicate, 0, 0)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForProcessWindow(session, owner, predicate, 5000, 0)).ParamName);
			Assert.AreEqual("predicate", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.FindProcessWindow(session, owner, null!)).ParamName);
		}

		[TestMethod]
		[DoNotParallelize]
		[DataRow("OwnerChild")]
		[DataRow("OwnerDescendant")]
		[DataRow("DesktopChild")]
		[DataRow("DesktopDescendant")]
		public void Find_RealUiaFallbackPreservesRoute(string mode)
		{
			using var ready = new ManualResetEventSlim();

			Forms.Form? ownerForm = null;
			Exception? fixtureError = null;

			IntPtr ownerHandle = IntPtr.Zero;
			IntPtr targetHandle = IntPtr.Zero;

			bool ownerRoute = mode.StartsWith("Owner");
			bool descendant = mode.EndsWith("Descendant");

			var uiThread = new Thread(() =>
			{
				try
				{
					using var owner = new Forms.Form
					{
						Text = "RH01 Owner",
						Width = 500,
						Height = 400
					};

					using var otherRoot = new Forms.Form
					{
						Text = "RH01 Other Root",
						Width = 500,
						Height = 400
					};

					using var panel = new Forms.Panel
					{
						Dock = Forms.DockStyle.Fill
					};

					using var target = new Forms.Form
					{
						Text = "RH01 Target",
						Width = 240,
						Height = 180,
						TopLevel = mode == "DesktopChild"
					};

					ownerForm = owner;
					owner.Show();

					if (mode == "DesktopChild")
					{
						target.Show();
					}
					else
					{
						Forms.Form root = ownerRoute
							? owner
							: otherRoot;

						if (!ownerRoute)
						{
							otherRoot.Show();
						}

						if (descendant)
						{
							root.Controls.Add(panel);
							panel.Controls.Add(target);
						}
						else
						{
							root.Controls.Add(target);
						}

						target.Show();
					}

					ownerHandle = owner.Handle;
					targetHandle = target.Handle;

					owner.BeginInvoke(new Action(() => ready.Set()));

					Forms.Application.Run(owner);
				}
				catch (Exception ex)
				{
					fixtureError = ex;
					ready.Set();
				}
			});

			uiThread.IsBackground = true;
			uiThread.SetApartmentState(ApartmentState.STA);
			uiThread.Start();

			try
			{
				Assert.IsTrue(
					ready.Wait(10000),
					"UI fixture startup timed out.");

				Assert.IsNull(fixtureError, fixtureError?.ToString());

				Assert.AreNotEqual(IntPtr.Zero, ownerHandle);
				Assert.AreNotEqual(IntPtr.Zero, targetHandle);

				using var process = Process.GetCurrentProcess();

				var application = FlaUI.Core.Application.Attach(process.Id);

				using var session = new GuiSession(
					application,
					new UIA2Automation());

				Window ownerWindow = session.Automation
					.FromHandle(ownerHandle)
					.AsWindow();

				AutomationElement targetElement = session.Automation
					.FromHandle(targetHandle);

				AutomationElement searchRoot = ownerRoute
					? ownerWindow
					: session.Automation.GetDesktop();

				Func<AutomationElement, bool> predicate = element =>
					element.Properties.NativeWindowHandle.ValueOrDefault
						== targetHandle;

				bool inChildren = searchRoot
					.FindAllChildren(cf => cf
						.ByControlType(ControlType.Window)
						.And(cf.ByProcessId(process.Id)))
					.Any(predicate);

				bool inDescendants = searchRoot
					.FindAllDescendants(cf => cf
						.ByControlType(ControlType.Window)
						.And(cf.ByProcessId(process.Id)))
					.Any(predicate);

				Console.WriteLine(
					$"Mode={mode} " +
					$"ControlType={targetElement.Properties.ControlType.ValueOrDefault} " +
					$"InChildren={inChildren} " +
					$"InDescendants={inDescendants}");

				Assert.IsTrue(
					inDescendants,
					"Fixture target is not exposed as a UIA Window.");

				Assert.AreEqual(
					!descendant,
					inChildren,
					"Fixture UIA hierarchy differs from the intended route.");

				using var log = new TestLog();

				var waiter = new ProcessWindowWaiter(log.Logger);

				Window actual = waiter.FindProcessWindow(
					session,
					ownerWindow,
					predicate,
					"RH01-Missing-" + Guid.NewGuid().ToString("N"));

				foreach (string line in log.Lines)
				{
					Console.WriteLine(line);
				}

				string expectedRoute = ownerRoute ? "Owner" : "Desktop";

				Assert.IsNotNull(actual);

				Assert.AreEqual(
					targetHandle,
					actual.Properties.NativeWindowHandle.ValueOrDefault);

				Assert.IsTrue(log.Lines.Any(line =>
					line.Contains(
						"ProcessWindowWaiter.NativeOwner Found=False")));

				Assert.IsTrue(log.Lines.Any(line =>
					line.Contains(
						$"ProcessWindowWaiter.FindProcessWindow Route={expectedRoute} ")));

				if (ownerRoute)
				{
					Assert.IsTrue(log.Lines.Any(line =>
						line.Contains("DesktopMs=0")));
				}
			}
			finally
			{
				if (ownerForm != null &&
					ownerForm.IsHandleCreated &&
					!ownerForm.IsDisposed)
				{
					ownerForm.BeginInvoke(
						new Action(() => ownerForm.Close()));
				}

				Assert.IsTrue(
					uiThread.Join(10000),
					"UI fixture thread did not terminate.");
			}
		}

		private static Window wait(ProcessWindowWaiter processWaiter, bool hasOwner, Func<Window> findWindow, TimeBudget budget, int timeoutMs, int intervalMs, FakeTimeSource clock, IWaitScheduler scheduler)
		{
			return hasOwner
				? processWaiter.WaitForOwnedProcessWindow(findWindow, budget, timeoutMs, intervalMs, clock, scheduler)
				: processWaiter.WaitForProcessWindow(findWindow, budget, timeoutMs, intervalMs, new PollingWaiter(clock, scheduler));
		}

		private static void assertParentTiming(TestLog log, bool hasOwner, string result, int attempts, bool noSearch = false, bool noSleep = false)
		{
			string[] parentLines = log.Lines.Where(line => line.Contains("[Timing] ProcessWindowWaiter.WaitForProcessWindow ")).ToArray();
			Assert.AreEqual(hasOwner ? 1 : 0, parentLines.Length);
			if (!hasOwner)
			{
				Assert.AreEqual(0, log.Lines.Count);
				return;
			}
			Match match = Regex.Match(parentLines[0], @"^\[\d{2}:\d{2}:\d{2}\.\d{3}\] \[Timing\] ProcessWindowWaiter\.WaitForProcessWindow Result=(PASS|FAIL) Attempts=(\d+) TotalMs=(\d+) SearchMs=(\d+) SleepMs=(\d+)$");
			Assert.IsTrue(match.Success, parentLines[0]);
			Assert.AreEqual(result, match.Groups[1].Value);
			Assert.AreEqual(attempts, int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
			long totalMs = long.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
			long searchMs = long.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
			long sleepMs = long.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture);
			Assert.IsTrue(searchMs + sleepMs <= totalMs, parentLines[0]);
			// The parent uses a real Stopwatch, not the fake budget clock.
			// Assert exact zero only for phases that did not execute.
			if (noSearch)
			{
				Assert.AreEqual(0L, searchMs);
			}
			if (noSleep)
			{
				Assert.AreEqual(0L, sleepMs);
			}
		}

		private sealed class TestLog : IDisposable
		{
			private readonly TemporaryDirectory mDirectory = new TemporaryDirectory();
			internal ScenarioLogger Logger { get; }
			internal List<string> Lines { get; } = new List<string>();

			internal TestLog()
			{
				Logger = new ScenarioLogger(mDirectory.Path);
				try
				{
					Logger.ScenarioValidationStarted("ProcessWindowWaiter_Test.scenario");
					Logger.LogWritten += Lines.Add;
				}
				catch
				{
					Logger.Dispose();
					mDirectory.Dispose();
					throw;
				}
			}

			internal void CaptureEvidence(string caseName)
			{
				WaitTimingEvidence.Capture(
					Logger,
					mDirectory.Path,
					caseName);
			}

			public void Dispose()
			{
				try
				{
					Logger.Dispose();
				}
				finally
				{
					mDirectory.Dispose();
				}
			}
		}
	}
}
