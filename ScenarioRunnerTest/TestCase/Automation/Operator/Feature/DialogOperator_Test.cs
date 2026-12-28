using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA2;
using ScenarioRunner.Automation;
using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil.Waiting;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Forms = System.Windows.Forms;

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

				[TestMethod]
		[DoNotParallelize]
		[DataRow("Native", true, "Close")]
		[DataRow("Native", true, "Confirm")]
		[DataRow("Native", false, "Cancel")]
		[DataRow("Fallback", true, "Close")]
		[DataRow("Fallback", false, "Close")]
		[DataRow("NoButton", true, "None")]
		[DataRow("Fallback", true, "Missing")]
		[DataRow("Fallback", true, "ConfirmUndefined")]
		public void CheckMessage_RealDialogPreservesContract(string mode, bool hasMainWindow, string operation)
		{
			using var ready = new ManualResetEventSlim();
			using var nativeFinished = new ManualResetEventSlim();

			Forms.Form? ownerForm = null;
			Exception? fixtureError = null;
			Forms.DialogResult nativeResult = Forms.DialogResult.None;

			IntPtr ownerHandle = IntPtr.Zero;
			IntPtr targetHandle = IntPtr.Zero;

			string token = Guid.NewGuid().ToString("N");
			string caption = "RH01-Dialog-" + token;
			string message = "RH01-Message-" + token;

			bool native = mode == "Native";
			bool noButton = mode == "NoButton";

			var uiThread = new Thread(() =>
			{
				try
				{
					using var owner = new Forms.Form
					{
						Text = "RH01 Owner",
						Width = 600,
						Height = 400
					};

					using var customDialog = new Forms.Form
					{
						Name = "RH01CustomDialog",
						Text = caption,
						Width = 500,
						Height = 200,
						ControlBox = !noButton,
						MinimizeBox = false,
						MaximizeBox = false
					};

					ownerForm = owner;
					owner.Show();
					ownerHandle = owner.Handle;

					if (native)
					{
						owner.BeginInvoke(new Action(() =>
						{
							ready.Set();

							try
							{
								nativeResult = Forms.MessageBox.Show(
									owner,
									message,
									caption,
									Forms.MessageBoxButtons.OKCancel);
							}
							catch (Exception ex)
							{
								fixtureError = ex;
							}
							finally
							{
								nativeFinished.Set();
							}
						}));
					}
					else
					{
						var label = new Forms.Label
						{
							Text = message,
							AutoSize = true,
							Left = 20,
							Top = 20
						};

						customDialog.Controls.Add(label);

						if (!noButton)
						{
							var button = new Forms.Button
							{
								Name = "Rh01OkButton",
								Text = "OK",
								Left = 20,
								Top = 70,
								Width = 100
							};

							button.Click += (_, _) => customDialog.Close();

							customDialog.Controls.Add(button);
						}

						customDialog.Show(owner);

						owner.BeginInvoke(new Action(() => ready.Set()));
					}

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
				Assert.IsTrue(ready.Wait(10000), "UI fixture startup timed out.");

				Assert.IsNull(fixtureError, fixtureError?.ToString());

				Assert.IsTrue(SpinWait.SpinUntil(() =>
				{
					targetHandle = FindWindow(null, caption);

					return targetHandle != IntPtr.Zero;
				}, 10000), "Target dialog was not created.");

				using var process = Process.GetCurrentProcess();

				var application = FlaUI.Core.Application.Attach(process.Id);

				using var session = new GuiSession(application, new UIA2Automation());

				Window ownerWindow = session.Automation.FromHandle(ownerHandle).AsWindow();

				session.MainWindow = hasMainWindow ? ownerWindow : null!;

				var dialogOperator = new DialogOperator();

				// Verify the dedicated MessageBox search independently.
				MethodInfo? searchMethod = typeof(DialogOperator).GetMethod(
					"tryFindMessageBox",
					BindingFlags.Instance | BindingFlags.NonPublic);

				Assert.IsNotNull(searchMethod);

				object?[] arguments =
				{
					session,
					hasMainWindow ? ownerHandle : IntPtr.Zero,
					message,
					null,
					null
				};

				bool dedicatedFound = false;

				if (native)
				{
					dedicatedFound = SpinWait.SpinUntil(() =>
						(bool)searchMethod.Invoke(dialogOperator, arguments)!, 5000);
				}
				else
				{
					dedicatedFound = (bool)searchMethod.Invoke(dialogOperator, arguments)!;
				}

				Console.WriteLine(
					$"Mode={mode} MainWindow={hasMainWindow} " +
					$"DedicatedFound={dedicatedFound} " +
					$"Operation={operation}");

				Assert.AreEqual(native, dedicatedFound);

				if (native)
				{
					var dedicatedDialog = (Window)arguments[3]!;

					Assert.AreEqual(
						targetHandle,
						dedicatedDialog.Properties.NativeWindowHandle
							.ValueOrDefault);
				}
				else
				{
					Assert.IsNull(arguments[3]);
					Assert.IsNull(arguments[4]);
				}

				// Seed the cache with unrelated elements.
				session.LastCheckedDialog = ownerWindow;
				session.LastCheckedDialogButtons = new AutomationElement[] { ownerWindow };

				dialogOperator.CheckMessage(session, message);

				Assert.IsNotNull(session.LastCheckedDialog);
				Assert.IsNotNull(session.LastCheckedDialogButtons);

				Assert.AreEqual(
					targetHandle,
					session.LastCheckedDialog.Properties.NativeWindowHandle
						.ValueOrDefault);

				Assert.AreNotSame(ownerWindow, session.LastCheckedDialog);

				if (native)
				{
					string[] buttonIds = session.LastCheckedDialogButtons
						.Select(button =>
							button.Properties.AutomationId.ValueOrDefault)
						.ToArray();

					CollectionAssert.Contains(buttonIds, "1");
					CollectionAssert.Contains(buttonIds, "2");
				}
				else if (noButton)
				{
					Assert.HasCount(0, session.LastCheckedDialogButtons);
				}
				else
				{
					Assert.IsTrue(
						session.LastCheckedDialogButtons.Any(button =>
							button.Properties.Name.ValueOrDefault == "OK"));
				}

				Console.WriteLine($"CachedButtons={session.LastCheckedDialogButtons.Length}");

				switch (operation)
				{
					case "Close":
						dialogOperator.Close(session);
						break;

					case "Confirm":
						dialogOperator.Confirm(session);
						break;

					case "Cancel":
						dialogOperator.Cancel(session);
						break;

					case "Missing":
						var missingError = Assert.ThrowsExactly<InvalidOperationException>(() => dialogOperator.CheckMessage(session, "Missing-" + token));

						Assert.AreEqual("Process window was not found within 5000 ms.", missingError.Message);

						Assert.IsNull(session.LastCheckedDialog);
						Assert.IsNull(session.LastCheckedDialogButtons);

						// The existing dialog must be discoverable again.
						dialogOperator.CheckMessage(session, message);

						Assert.AreEqual(
							targetHandle,
							session.LastCheckedDialog.Properties
								.NativeWindowHandle.ValueOrDefault);

						dialogOperator.Close(session);
						break;

					case "ConfirmUndefined":
						var confirmError = Assert.ThrowsExactly<InvalidOperationException>(() => dialogOperator.Confirm(session));

						StringAssert.Contains(confirmError.Message, "Confirm operation is not defined for this dialog.");

						Assert.IsTrue(IsWindow(targetHandle));

						break;
				}

				if (operation != "None")
				{
					Assert.IsNull(session.LastCheckedDialog);
					Assert.IsNull(session.LastCheckedDialogButtons);
				}

				if (operation == "Close" ||
					operation == "Confirm" ||
					operation == "Cancel" ||
					operation == "Missing")
				{
					Assert.IsFalse(IsWindow(targetHandle));
				}

				if (native)
				{
					Assert.IsTrue(nativeFinished.Wait(5000));

					Forms.DialogResult expectedResult =
						operation == "Cancel"
							? Forms.DialogResult.Cancel
							: Forms.DialogResult.OK;

					Assert.AreEqual(expectedResult, nativeResult);

					Console.WriteLine($"DialogResult={nativeResult}");
				}

				Console.WriteLine(
					$"DialogExists={IsWindow(targetHandle)} " +
					$"DialogCacheCleared={session.LastCheckedDialog == null} " +
					$"ButtonCacheCleared={session.LastCheckedDialogButtons == null}");
			}
			finally
			{
				if (targetHandle == IntPtr.Zero)
				{
					targetHandle = FindWindow(null, caption);
				}

				if (targetHandle != IntPtr.Zero && IsWindow(targetHandle))
				{
					PostMessage(
						targetHandle,
						0x0010,
						IntPtr.Zero,
						IntPtr.Zero);
				}

				if (ownerForm != null &&
					ownerForm.IsHandleCreated &&
					!ownerForm.IsDisposed)
				{
					ownerForm.BeginInvoke(new Action(() => ownerForm.Close()));
				}

				Assert.IsTrue(uiThread.Join(10000), "UI fixture thread did not terminate.");
			}
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr FindWindow(string? className, string windowName);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool IsWindow(IntPtr windowHandle);

		[DllImport("user32.dll", SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool PostMessage(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam);
	}
}
