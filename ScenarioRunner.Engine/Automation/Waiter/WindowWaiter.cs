using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using ScenarioRunner.Waiting;
using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace ScenarioRunner.Automation.Waiter
{
	public class WindowWaiter
	{
		private const int DEFAULT_TIMEOUT_MS = 5000;
		private const int DEFAULT_INTERVAL_MS = 100;
		private const int WINDOW_CLOSED_INTERVAL_MS = 50;

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool IsWindow(IntPtr hWnd);

		public Window FindWindow(GuiSession session, Func<AutomationElement, bool> predicate)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (predicate == null)
			{
				throw new ArgumentNullException(nameof(predicate));
			}

			AutomationElement desktop = session.Automation.GetDesktop();

			AutomationElement windowElement = desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window)).FirstOrDefault(predicate);

			if (windowElement == null)
			{
				windowElement = desktop.FindAllDescendants(cf => cf.ByControlType(ControlType.Window)).FirstOrDefault(predicate);
			}

			return windowElement?.AsWindow();
		}

		public Window WaitForWindow(GuiSession session, Func<AutomationElement, bool> predicate)
		{
			return WaitForWindow(session, predicate, DEFAULT_TIMEOUT_MS, DEFAULT_INTERVAL_MS);
		}

		public Window WaitForWindow(GuiSession session, Func<AutomationElement, bool> predicate, int timeoutMs, int intervalMs)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (predicate == null)
			{
				throw new ArgumentNullException(nameof(predicate));
			}

			validateWaitArguments(timeoutMs, intervalMs);

			TimeBudget budget = TimeBudget.Start(timeoutMs);

			return WaitForWindow(
				() => FindWindow(session, predicate),
				budget,
				timeoutMs,
				intervalMs,
				PollingWaiter.Default);
		}

		internal static Window WaitForWindow(Func<Window> findWindow, TimeBudget budget, int timeoutMs, int intervalMs, PollingWaiter waiter)
		{
			WaitResult<Window> result = waiter.Wait(
				findWindow,
				window => window != null,
				budget,
				intervalMs);

			if (result.IsSuccess)
			{
				return result.Value;
			}

			throw new InvalidOperationException($"Window was not found within {timeoutMs} ms.");
		}

		public void WaitForWindowClosed(Window window)
		{
			WaitForWindowClosed(window, DEFAULT_TIMEOUT_MS, WINDOW_CLOSED_INTERVAL_MS);
		}

		public void WaitForWindowClosed(Window window, int timeoutMs, int intervalMs)
		{
			if (window == null)
			{
				throw new ArgumentNullException(nameof(window));
			}

			WaitForWindowClosed(
				() => window.Properties.NativeWindowHandle.ValueOrDefault,
				IsWindow,
				timeoutMs,
				intervalMs,
				StopwatchTimeSource.Instance,
				PollingWaiter.Default);
		}

		public void WaitForWindowClosed(IntPtr windowHandle, int timeoutMs, int intervalMs)
		{
			WaitForWindowClosed(
				windowHandle,
				IsWindow,
				timeoutMs,
				intervalMs,
				StopwatchTimeSource.Instance,
				PollingWaiter.Default);
		}

		public void WaitForWindowClosed(IntPtr windowHandle)
		{
			WaitForWindowClosed(windowHandle, DEFAULT_TIMEOUT_MS, WINDOW_CLOSED_INTERVAL_MS);
		}

		internal static void WaitForWindowClosed(Func<IntPtr> getWindowHandle, Func<IntPtr, bool> isWindow, int timeoutMs, int intervalMs, ITimeSource timeSource, PollingWaiter waiter)
		{
			validateWaitArguments(timeoutMs, intervalMs);

			TimeBudget budget = TimeBudget.Start(timeoutMs, timeSource);

			IntPtr windowHandle = getWindowHandle();

			validateWindowHandle(windowHandle);

			waitForWindowClosed(
				windowHandle,
				isWindow,
				budget,
				timeoutMs,
				intervalMs,
				waiter);
		}

		internal static void WaitForWindowClosed(IntPtr windowHandle, Func<IntPtr, bool> isWindow, int timeoutMs, int intervalMs, ITimeSource timeSource, PollingWaiter waiter)
		{
			validateWindowHandle(windowHandle);
			validateWaitArguments(timeoutMs, intervalMs);

			TimeBudget budget = TimeBudget.Start(timeoutMs, timeSource);

			waitForWindowClosed(
				windowHandle,
				isWindow,
				budget,
				timeoutMs,
				intervalMs,
				waiter);
		}

		private static void waitForWindowClosed(IntPtr windowHandle, Func<IntPtr, bool> isWindow, TimeBudget budget, int timeoutMs, int intervalMs, PollingWaiter waiter)
		{
			if (waiter.Wait(() => !isWindow(windowHandle), budget, intervalMs))
			{
				return;
			}

			throw new InvalidOperationException($"Window was not closed within {timeoutMs} ms.");
		}

		private static void validateWindowHandle(IntPtr windowHandle)
		{
			if (windowHandle == IntPtr.Zero)
			{
				throw new InvalidOperationException("Window has no native window handle.");
			}
		}

		private static void validateWaitArguments(int timeoutMs, int intervalMs)
		{
			if (timeoutMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(timeoutMs));
			}

			if (intervalMs <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(intervalMs));
			}
		}
	}
}
