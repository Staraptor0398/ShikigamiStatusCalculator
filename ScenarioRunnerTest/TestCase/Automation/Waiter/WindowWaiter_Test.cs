using FlaUI.Core.AutomationElements;
using FlaUI.UIA2;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;
using System.Runtime.InteropServices;

namespace ScenarioRunnerTest.TestCase.Automation.Waiter
{
	[TestClass]
	public class WindowWaiter_Test
	{
		// SW-01: The desktop wrapper is only a reference token, not a FindWindow result.
		[TestMethod]
		[DoNotParallelize]
		[DataRow(1, false)]
		[DataRow(3, false)]
		[DataRow(1, true)]
		public void WaitForWindow_ReturnsSameObservedWindow(int successAttempt, bool late)
		{
			using var automation = new UIA2Automation();
			Window expected = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(expected);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			int attempts = 0;

			Window actual = WindowWaiter.WaitForWindow(() =>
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
			}, budget, 5000, 100, waiter);

			Assert.AreSame(expected, actual);
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForWindow_MissingOrExpiredThrowsExistingException(bool expired)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired)
			{
				clock.AdvanceTicks(50000);
			}
			int attempts = 0;

			var error = Assert.ThrowsExactly<InvalidOperationException>(() => WindowWaiter.WaitForWindow(() =>
			{
				attempts++;
				clock.AdvanceTicks(49500);
				return null!;
			}, budget, 5000, 100, waiter));

			Assert.AreEqual("Window was not found within 5000 ms.", error.Message);
			Assert.AreEqual(expired ? 0 : 1, attempts);
			CollectionAssert.AreEqual(expired ? Array.Empty<int>() : new[] { 50 }, scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		public void WaitForWindow_ObservationExceptionIsPropagated()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var expected = new OperationCanceledException("observation");
			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => WindowWaiter.WaitForWindow(() =>
			{
				clock.AdvanceTicks(60000);
				throw expected;
			}, TimeBudget.Start(5000, clock), 5000, 100, waiter));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}

		// SW-02: both entry paths use the same HWND wait implementation.
		[TestMethod]
		[DataRow(true, 1, 50)]
		[DataRow(true, 3, 50)]
		[DataRow(false, 1, 50)]
		[DataRow(false, 3, 100)]
		public void WaitForWindowClosed_StopsOnFirstInvalidHandle(bool acquireHandle, int successAttempt, int intervalMs)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var handle = new IntPtr(123);
			int acquisitions = 0;
			int attempts = 0;
			Func<IntPtr, bool> isWindow = observed =>
			{
				Assert.AreEqual(handle, observed);
				return ++attempts < successAttempt;
			};

			if (acquireHandle)
			{
				WindowWaiter.WaitForWindowClosed(() => { acquisitions++; return handle; }, isWindow, 5000, intervalMs, clock, waiter);
			}
			else
			{
				WindowWaiter.WaitForWindowClosed(handle, isWindow, 5000, intervalMs, clock, waiter);
			}

			Assert.AreEqual(acquireHandle ? 1 : 0, acquisitions);
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(intervalMs, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void WaitForWindowClosed_StillValidAtDeadlineThrows(bool acquireHandle)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int attempts = 0;
			Func<IntPtr, bool> isWindow = _ => { attempts++; clock.AdvanceTicks(49750); return true; };
			Action run = acquireHandle
				? () => WindowWaiter.WaitForWindowClosed(() => new IntPtr(123), isWindow, 5000, 50, clock, waiter)
				: () => WindowWaiter.WaitForWindowClosed(new IntPtr(123), isWindow, 5000, 50, clock, waiter);

			var error = Assert.ThrowsExactly<InvalidOperationException>(run);
			Assert.AreEqual("Window was not closed within 5000 ms.", error.Message);
			Assert.AreEqual(1, attempts);
			CollectionAssert.AreEqual(new[] { 25 }, scheduler.SleepRequests.ToArray());
		}

		// SW-03: HWND preparation is inside the budget and is performed only once.
		[TestMethod]
		[DataRow(50000L, false)]
		[DataRow(60000L, false)]
		[DataRow(49999L, true)]
		public void WaitForWindowClosed_HandleAcquisitionConsumesBudget(long preparationTicks, bool success)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int acquisitions = 0;
			int attempts = 0;
			Action run = () => WindowWaiter.WaitForWindowClosed(() =>
			{
				acquisitions++;
				clock.AdvanceTicks(preparationTicks);
				return new IntPtr(123);
			}, _ => { attempts++; clock.AdvanceTicks(100); return false; }, 5000, 50, clock, waiter);
			if (success)
			{
				run();
			}
			else
			{
				Assert.AreEqual("Window was not closed within 5000 ms.", Assert.ThrowsExactly<InvalidOperationException>(run).Message);
			}
			Assert.AreEqual(1, acquisitions);
			Assert.AreEqual(success ? 1 : 0, attempts);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
			Assert.AreEqual(0, scheduler.YieldCount);
		}

		[TestMethod]
		public void WaitForWindowClosed_ZeroAfterAcquisitionRetainsError()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int acquisitions = 0;
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => WindowWaiter.WaitForWindowClosed(() =>
			{
				acquisitions++;
				clock.AdvanceTicks(50000);
				return IntPtr.Zero;
			}, _ => throw new AssertFailedException("IsWindow must not run"), 5000, 50, clock, waiter));
			Assert.AreEqual("Window has no native window handle.", error.Message);
			Assert.AreEqual(1, acquisitions);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}

		[TestMethod]
		[DataRow(0, 50, "timeoutMs")]
		[DataRow(5000, 0, "intervalMs")]
		public void WaitForWindowClosed_InvalidTimeArgumentsPrecedeAcquisition(int timeoutMs, int intervalMs, string parameter)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var error = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => WindowWaiter.WaitForWindowClosed(
				() => throw new AssertFailedException("HWND acquisition must not run"),
				_ => throw new AssertFailedException("IsWindow must not run"), timeoutMs, intervalMs, clock, waiter));
			Assert.AreEqual(parameter, error.ParamName);
			Assert.AreEqual(0, clock.TimestampReadCount);
		}

		[TestMethod]
		public void WaitForWindowClosed_PublicArgumentContracts()
		{
			var waiter = new WindowWaiter();
			Assert.AreEqual("window", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForWindowClosed((Window)null!, 0, 0)).ParamName);
			Assert.AreEqual("Window has no native window handle.", Assert.ThrowsExactly<InvalidOperationException>(() => waiter.WaitForWindowClosed(IntPtr.Zero, 0, 0)).Message);
			Assert.AreEqual("timeoutMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForWindowClosed(new IntPtr(123), 0, 50)).ParamName);
			Assert.AreEqual("intervalMs", Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => waiter.WaitForWindowClosed(new IntPtr(123), 5000, 0)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForWindow(null!, null!, 0, 0)).ParamName);
		}

		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void WaitForWindowClosed_ObservationOrAcquisitionExceptionIsPropagated(bool acquisition)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var expected = new OperationCanceledException("window");
			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => WindowWaiter.WaitForWindowClosed(() =>
			{
				if (acquisition)
				{
					clock.AdvanceTicks(60000);
					throw expected;
				}
				return new IntPtr(123);
			}, _ => { clock.AdvanceTicks(60000); throw expected; }, 5000, 50, clock, waiter));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}

		// Real Win32 handle; no external process or real sleep is necessary.
		[TestMethod]
		public void WaitForWindowClosed_RealHandleBecomesInvalid()
		{
			IntPtr handle = CreateWindowEx(0, "STATIC", "ScenarioRunnerTest_" + Guid.NewGuid().ToString("N"), 0,
				0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, GetModuleHandle(null), IntPtr.Zero);
			Assert.AreNotEqual(IntPtr.Zero, handle, "CreateWindowEx failed: " + Marshal.GetLastWin32Error());
			bool destroyed = false;
			try
			{
				Assert.IsTrue(IsWindow(handle));
				var clock = new FakeTimeSource();
				var scheduler = new FakeWaitScheduler(clock);
				var waiter = new PollingWaiter(clock, scheduler);
				scheduler.SleepAction = ms =>
				{
					Assert.IsTrue(DestroyWindow(handle));
					destroyed = true;
					clock.AdvanceTicks(ms * 10L);
				};
				WindowWaiter.WaitForWindowClosed(handle, IsWindow, 5000, 50, clock, waiter);
				Assert.IsFalse(IsWindow(handle));
				CollectionAssert.AreEqual(new[] { 50 }, scheduler.SleepRequests.ToArray());
				new WindowWaiter().WaitForWindowClosed(handle);
			}
			finally
			{
				if (!destroyed && IsWindow(handle))
				{
					Assert.IsTrue(DestroyWindow(handle));
				}
			}
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr CreateWindowEx(uint extendedStyle, string className, string windowName, uint style,
			int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr GetModuleHandle(string? moduleName);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool IsWindow(IntPtr handle);

		[DllImport("user32.dll", SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool DestroyWindow(IntPtr handle);
	}
}
