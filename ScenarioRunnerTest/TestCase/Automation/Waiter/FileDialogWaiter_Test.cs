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
	public class FileDialogWaiter_Test
	{
		private const string TIMEOUT_MESSAGE = "File dialog was not found within 5000 ms.";

		// FDW-A01/A04, B01/B02/B03/B08/B11/B12, D01: the wrapper is a reference token only.
		[TestMethod]
		[DoNotParallelize]
		[DataRow("1", 1, "NativeOwner", 0L, "N1", 1)]
		[DataRow("11", 2, "NativeOwner", 21630L, "N1 N2", 2)]
		[DataRow("111", 3, "NativeOwner", 0L, "N1 N2 N3", 3)]
		[DataRow("111111", 6, "NativeOwner", 0L, "N1 N2 N3 N4 N5 N6", 6)]
		[DataRow("1111111", 7, "NativeOwner", 0L, "N1 N2 N3 N4 N5 N6 O6 D6 N7", 7)]
		[DataRow("111111", 6, "OwnerDescendant", 0L, "N1 N2 N3 N4 N5 N6 O6", 6)]
		[DataRow("111111", 6, "Desktop", 0L, "N1 N2 N3 N4 N5 N6 O6 D6", 6)]
		[DataRow("1111111", 7, "Desktop", 0L, "N1 N2 N3 N4 N5 N6 O6 D6 N7 O7 D7", 7)]
		[DataRow("110111111", 9, "Desktop", 0L, "N1 N2 N3 O3 D3 N4 N5 N6 N7 N8 N9 O9 D9", 8)]
		[DataRow("1111110111111", 13, "Desktop", 0L, "N1 N2 N3 N4 N5 N6 O6 D6 N7 O7 D7 N8 N9 N10 N11 N12 N13 O13 D13", 12)]
		[DataRow("1", 1, "NativeOwner", 60000L, "N1", 1)]
		[DataRow("0", 1, "Desktop", 50000L, "N1 O1 D1", 0)]
		[DataRow("111111", 6, "Desktop", 45000L, "N1 N2 N3 N4 N5 N6 O6 D6", 6)]
		public void OwnedWait_PreservesGraceOrderAndReturnsSameElements(string candidates, int successAttempt, string route, long searchTicks, string expectedTrace, int candidateAttempts)
		{
			using var automation = new UIA2Automation();
			FileDialogElements expected = createElements(automation);
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var trace = new List<string>();
			var waiter = new FileDialogWaiter(log.Logger);
			FileDialogElements actual = waiter.WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) =>
				{
					trace.Add($"N{attempt}");
					hasCandidate = candidates[attempt - 1] == '1';
					// The long initial search case models a candidate that is not ready yet.
					if ((searchTicks == 21630L && attempt == 1) || (searchTicks != 21630L && attempt == successAttempt))
					{
						clock.AdvanceTicks(searchTicks);
					}
					return attempt == successAttempt && route == "NativeOwner" ? expected : null!;
				},
				attempt =>
				{
					trace.Add($"O{attempt}");
					if (searchTicks == 45000L && attempt == 6) clock.AdvanceTicks(2000);
					return attempt == successAttempt && route == "OwnerDescendant" ? expected : null!;
				},
				attempt =>
				{
					trace.Add($"D{attempt}");
					if (searchTicks == 45000L && attempt == 6) clock.AdvanceTicks(1000);
					return attempt == successAttempt && route == "Desktop" ? expected : null!;
				}, TimeBudget.Start(5000, clock), clock, scheduler);

			Assert.AreSame(expected, actual);
			Assert.AreSame(expected.Dialog, actual.Dialog);
			Assert.AreSame(expected.Descendants, actual.Descendants);
			Assert.AreSame(expected.FileNameComboBoxCandidates, actual.FileNameComboBoxCandidates);
			Assert.AreSame(expected.FileNameEdits, actual.FileNameEdits);
			CollectionAssert.AreEqual(expectedTrace.Split(' '), trace.ToArray());
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, scheduler.YieldCount);
			if (searchTicks == 45000L) Assert.AreEqual(53000L, clock.Timestamp);
			assertParent(log, "PASS", route, successAttempt, candidateAttempts, noSleep: successAttempt == 1,
				noOwner: !trace.Any(x => x.StartsWith("O")), noDesktop: !trace.Any(x => x.StartsWith("D")));

			if (route == "NativeOwner")
			{
				if (candidates == "1" && successAttempt == 1)
				{
					log.CaptureEvidence(
						searchTicks == 60000L
							? "FDW-LateSuccess"
							: "FDW-Success-1");
				}
				else if (candidates == "11" && successAttempt == 2)
				{
					log.CaptureEvidence("FDW-Success-2");
				}
			}
		}

		// FDW-A02/A03/A05/A06, B09/B10/B12, E02: no forced fallback while grace remains.
		[TestMethod]
		[DataRow(true, 49500L, false, 50, 0)]
		[DataRow(true, 50000L, false, 0, 0)]
		[DataRow(true, 60000L, false, 0, 0)]
		[DataRow(true, 49996L, false, 0, 4)]
		[DataRow(false, 49500L, false, 50, 0)]
		[DataRow(false, 50000L, false, 0, 0)]
		[DataRow(false, 60000L, false, 0, 0)]
		[DataRow(false, 49996L, false, 0, 4)]
		[DataRow(false, 0L, true, 0, 0)]
		public void OwnedWait_DeadlineStopsNewTrials(bool candidate, long searchTicks, bool expired, int sleepMs, int yields)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var trace = new List<string>();
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired) clock.AdvanceTicks(50000);
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => { trace.Add($"N{attempt}"); hasCandidate = candidate; clock.AdvanceTicks(searchTicks); return null!; },
				attempt => { trace.Add($"O{attempt}"); return null!; },
				attempt => { trace.Add($"D{attempt}"); return null!; }, budget, clock, scheduler));
			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
			CollectionAssert.AreEqual(expired ? Array.Empty<string>() : candidate ? new[] { "N1" } : new[] { "N1", "O1", "D1" }, trace.ToArray());
			CollectionAssert.AreEqual(sleepMs == 0 ? Array.Empty<int>() : new[] { sleepMs }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(yields, scheduler.YieldCount);
			Assert.IsTrue(budget.IsExpired);
			assertParent(log, "FAIL", "None", expired ? 0 : 1, !expired && candidate ? 1 : 0,
				noSleep: sleepMs == 0, noNative: expired, noOwner: expired || candidate, noDesktop: expired || candidate);

			if (!candidate)
			{
				if (expired)
				{
					log.CaptureEvidence("FDW-ZeroAttempt");
				}
				else if (searchTicks == 50000L)
				{
					log.CaptureEvidence("FDW-Failure");
				}
			}
		}

		// FDW-B11: once grace is spent, the admitted fallback chain completes even after expiry.
		[TestMethod]
		public void OwnedWait_ExhaustedGraceLateMissCompletesFallbackWithoutSeventhTrial()
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var trace = new List<string>();
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => { trace.Add($"N{attempt}"); hasCandidate = true; if (attempt == 6) clock.AdvanceTicks(45000); return null!; },
				attempt => { trace.Add($"O{attempt}"); clock.AdvanceTicks(2000); return null!; },
				attempt => { trace.Add($"D{attempt}"); clock.AdvanceTicks(1000); return null!; }, TimeBudget.Start(5000, clock), clock, scheduler));
			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
			CollectionAssert.AreEqual("N1 N2 N3 N4 N5 N6 O6 D6".Split(' '), trace.ToArray());
			CollectionAssert.AreEqual(Enumerable.Repeat(100, 5).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(53000L, clock.Timestamp);
			assertParent(log, "FAIL", "None", 6, 6);
		}

		// FDW-A06, B10: exercise both normal and grace paths through the same scheduler.
		[TestMethod]
		[DataRow(true, "Early")]
		[DataRow(true, "Oversleep")]
		[DataRow(true, "ShortEarly")]
		[DataRow(false, "Early")]
		[DataRow(false, "Oversleep")]
		[DataRow(false, "ShortEarly")]
		public void OwnedWait_SleepReturnDoesNotExtendBudget(bool candidate, string mode)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			bool early = mode == "Early";
			bool shortPath = mode == "ShortEarly";
			int attempts = 0;
			int ownerCalls = 0;
			int desktopCalls = 0;
			scheduler.SleepAction = ms => clock.AdvanceTicks(shortPath ? (scheduler.SleepRequests.Count == 1 ? 300L : ms * 10L) : early ? 800L : 1600L);
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => { Assert.AreEqual(++attempts, attempt); hasCandidate = candidate; clock.AdvanceTicks(attempt == 1 ? (shortPath ? 49491L : 48500L) : 700L); return null!; },
				_ => { ownerCalls++; return null!; }, _ => { desktopCalls++; return null!; }, TimeBudget.Start(5000, clock), clock, scheduler));
			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
			Assert.AreEqual(early ? 2 : 1, attempts);
			Assert.AreEqual(candidate ? 0 : attempts, ownerCalls);
			Assert.AreEqual(ownerCalls, desktopCalls);
			CollectionAssert.AreEqual(shortPath ? new[] { 50, 20 } : new[] { 100 }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(shortPath ? 9 : 0, scheduler.YieldCount);
			Assert.AreEqual(mode == "Oversleep" ? 50100L : 50000L, clock.Timestamp);
			assertParent(log, "FAIL", "None", attempts, candidate ? attempts : 0, noOwner: candidate, noDesktop: candidate);
		}

		[TestMethod]
		public void OwnedWait_ReportsActualSleepAcrossGraceAndNormalPaths()
		{
			using var log = new TestLog();

			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);

			var trace = new List<string>();

			long observedSleepMs = 0;
			long observedYieldMs = 0;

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
				new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
					(int attempt, out bool hasCandidate) =>
					{
						trace.Add($"N{attempt}");

						hasCandidate = attempt == 1;

						clock.AdvanceTicks(
							attempt == 1 ? 48000L : 491L);

						return null!;
					},
					attempt =>
					{
						trace.Add($"O{attempt}");
						return null!;
					},
					attempt =>
					{
						trace.Add($"D{attempt}");
						return null!;
					},
					TimeBudget.Start(5000, clock),
					clock,
					scheduler));

			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);

			CollectionAssert.AreEqual(
				new[] { "N1", "N2", "O2", "D2" },
				trace.ToArray());

			CollectionAssert.AreEqual(
				new[] { 100, 50 },
				scheduler.SleepRequests.ToArray());

			Assert.AreEqual(1, scheduler.YieldCount);
			Assert.AreEqual(50000L, clock.Timestamp);

			assertParent(log, "FAIL", "None", 2, 1);

			string line = log.Lines.Single(x =>
				x.Contains("[Timing] FileDialogWaiter.WaitForFileDialog "));

			long sleepMs = readTimingValue("SleepMs");
			long otherMs = readTimingValue("OtherMs");

			Assert.IsTrue(observedSleepMs > 0);
			Assert.IsTrue(observedYieldMs > 0);
			Assert.IsTrue(sleepMs >= observedSleepMs);
			Assert.IsTrue(otherMs >= observedYieldMs);

			Console.WriteLine(line);
			Console.WriteLine($"ObservedSleepMs={observedSleepMs}");
			Console.WriteLine($"ObservedYieldMs={observedYieldMs}");

			log.CaptureEvidence("FDW-MeasuredFailure");

			long readTimingValue(string name)
			{
				return long.Parse(
					Regex.Match(line, $@"\b{name}=(\d+)").Groups[1].Value,
					CultureInfo.InvariantCulture);
			}
		}

		// FDW-A07/E01: exception identity and no subsequent route or trial.
		[TestMethod]
		[DataRow("Native", "N1", 0, 0, 0)]
		[DataRow("Owner", "N1 O1", 0, 0, 0)]
		[DataRow("Desktop", "N1 O1 D1", 0, 0, 0)]
		[DataRow("GraceSleep", "N1", 1, 1, 0)]
		[DataRow("Sleep", "N1 O1 D1", 0, 1, 0)]
		[DataRow("Yield", "N1 O1 D1", 0, 0, 1)]
		public void OwnedWait_PropagatesExceptionAndStops(string phase, string expectedTrace, int candidateAttempts, int sleeps, int yields)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var trace = new List<string>();
			var expected = new OperationCanceledException(phase);
			long observedSleepMs = 0;
			long observedYieldMs = 0;

			scheduler.SleepAction = _ =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(25);

				stopwatch.Stop();

				observedSleepMs = stopwatch.ElapsedMilliseconds;

				throw expected;
			};

			scheduler.YieldAction = () =>
			{
				var stopwatch = Stopwatch.StartNew();

				Thread.Sleep(25);

				stopwatch.Stop();

				observedYieldMs = stopwatch.ElapsedMilliseconds;

				throw expected;
			};

			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => { trace.Add($"N{attempt}"); hasCandidate = phase == "GraceSleep"; if (phase == "Native") throw expected; if (phase == "Yield") clock.AdvanceTicks(49996); return null!; },
				attempt => { trace.Add($"O{attempt}"); if (phase == "Owner") throw expected; return null!; },
				attempt => { trace.Add($"D{attempt}"); if (phase == "Desktop") throw expected; return null!; }, TimeBudget.Start(5000, clock), clock, scheduler));
			Assert.AreSame(expected, actual);
			CollectionAssert.AreEqual(expectedTrace.Split(' '), trace.ToArray());
			Assert.AreEqual(sleeps, scheduler.SleepRequests.Count);
			Assert.AreEqual(yields, scheduler.YieldCount);
			assertParent(log, "FAIL", "None", 1, candidateAttempts, noSleep: sleeps == 0, noOwner: !trace.Contains("O1"), noDesktop: !trace.Contains("D1"));

			string line = log.Lines.Single(x =>
				x.Contains("[Timing] FileDialogWaiter.WaitForFileDialog "));

			long sleepMs = readTimingValue("SleepMs");
			long otherMs = readTimingValue("OtherMs");

			if (phase == "GraceSleep" || phase == "Sleep")
			{
				Assert.IsTrue(observedSleepMs > 0);
				Assert.IsTrue(sleepMs >= observedSleepMs);
			}

			if (phase == "Yield")
			{
				Assert.IsTrue(observedYieldMs > 0);
				Assert.AreEqual(0L, sleepMs);
				Assert.IsTrue(otherMs >= observedYieldMs);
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

		// FDW-B13/A08: grace and attempt numbers belong to one invocation.
		[TestMethod]
		public void OwnedWait_NewInvocationResetsGraceAndAttemptNumbers()
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new FileDialogWaiter(log.Logger);
			var trace = new List<string>();
			for (int call = 0; call < 2; call++)
			{
				trace.Clear();
				log.Lines.Clear();
				var error = Assert.ThrowsExactly<InvalidOperationException>(() => waiter.WaitForOwnedFileDialog(
					(int attempt, out bool hasCandidate) => { trace.Add($"N{attempt}"); hasCandidate = true; if (attempt == 6) clock.AdvanceTicks(45000); return null!; },
					attempt => { trace.Add($"O{attempt}"); return null!; },
					attempt => { trace.Add($"D{attempt}"); return null!; }, TimeBudget.Start(5000, clock), clock, scheduler));
				Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
				CollectionAssert.AreEqual("N1 N2 N3 N4 N5 N6 O6 D6".Split(' '), trace.ToArray());
				assertParent(log, "FAIL", "None", 6, 6);
			}
			CollectionAssert.AreEqual(Enumerable.Repeat(100, 10).ToArray(), scheduler.SleepRequests.ToArray());
		}

		// FDW-A01/A04/A08/E04: ownerless path has its own attempt sequence and no parent log.
		[TestMethod]
		[DoNotParallelize]
		[DataRow(1, false)]
		[DataRow(3, false)]
		[DataRow(1, true)]
		public void OwnerlessWait_ReturnsSameElementsAndResetsAttempt(int successAttempt, bool late)
		{
			using var automation = new UIA2Automation();
			FileDialogElements expected = createElements(automation);
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new FileDialogWaiter(log.Logger);
			for (int call = 0; call < 2; call++)
			{
				var attempts = new List<int>();
				FileDialogElements actual = waiter.WaitForFileDialog(attempt =>
				{
					attempts.Add(attempt);
					if (attempt != successAttempt) return null!;
					if (late) clock.AdvanceTicks(60000);
					return expected;
				}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
				Assert.AreSame(expected, actual);
				CollectionAssert.AreEqual(Enumerable.Range(1, successAttempt).ToArray(), attempts.ToArray());
			}
			CollectionAssert.AreEqual(Enumerable.Repeat(100, 2 * (successAttempt - 1)).ToArray(), scheduler.SleepRequests.ToArray());
			Assert.AreEqual(0, log.Lines.Count);
		}

		[TestMethod]
		[DataRow(49500L, false, 50, 0)]
		[DataRow(50000L, false, 0, 0)]
		[DataRow(60000L, false, 0, 0)]
		[DataRow(49996L, false, 0, 4)]
		[DataRow(0L, true, 0, 0)]
		public void OwnerlessWait_StopsAtDeadline(long searchTicks, bool expired, int sleepMs, int yields)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired) clock.AdvanceTicks(50000);
			var attempts = new List<int>();
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new FileDialogWaiter(log.Logger).WaitForFileDialog(attempt =>
			{ attempts.Add(attempt); clock.AdvanceTicks(searchTicks); return null!; }, budget, new PollingWaiter(clock, scheduler)));
			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
			CollectionAssert.AreEqual(expired ? Array.Empty<int>() : new[] { 1 }, attempts.ToArray());
			CollectionAssert.AreEqual(sleepMs == 0 ? Array.Empty<int>() : new[] { sleepMs }, scheduler.SleepRequests.ToArray());
			Assert.AreEqual(yields, scheduler.YieldCount);
			Assert.AreEqual(0, log.Lines.Count);
		}

		[TestMethod]
		[DataRow("Early")]
		[DataRow("Oversleep")]
		[DataRow("ShortEarly")]
		public void OwnerlessWait_SleepReturnDoesNotExtendBudget(string mode)
		{
			using var log = new TestLog();

			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);

			TimeBudget budget = TimeBudget.Start(5000, clock);

			bool early = mode == "Early";
			bool shortPath = mode == "ShortEarly";

			int attempts = 0;

			scheduler.SleepAction = ms => clock.AdvanceTicks(
				shortPath
					? (scheduler.SleepRequests.Count == 1 ? 300L : ms * 10L)
					: early ? 800L : 1600L);

			var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
				new FileDialogWaiter(log.Logger).WaitForFileDialog(
					attempt =>
					{
						Assert.AreEqual(++attempts, attempt);

						clock.AdvanceTicks(
							attempt == 1
								? (shortPath ? 49491L : 48500L)
								: 700L);

						return null!;
					},
					budget,
					new PollingWaiter(clock, scheduler)));

			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);

			Assert.AreEqual(early ? 2 : 1, attempts);

			CollectionAssert.AreEqual(
				shortPath ? new[] { 50, 20 } : new[] { 100 },
				scheduler.SleepRequests.ToArray());

			Assert.AreEqual(
				shortPath ? 9 : 0,
				scheduler.YieldCount);

			Assert.AreEqual(
				mode == "Oversleep" ? 50100L : 50000L,
				clock.Timestamp);

			Assert.IsTrue(budget.IsExpired);
			Assert.AreEqual(0, log.Lines.Count);
		}

		[TestMethod]
		[DataRow("Search")]
		[DataRow("Sleep")]
		[DataRow("Yield")]
		public void OwnerlessWait_PropagatesException(string phase)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var expected = new OperationCanceledException(phase);
			int attempts = 0;
			scheduler.SleepAction = _ => throw expected;
			scheduler.YieldAction = () => throw expected;
			var actual = Assert.ThrowsExactly<OperationCanceledException>(() => new FileDialogWaiter(log.Logger).WaitForFileDialog(attempt =>
			{
				Assert.AreEqual(++attempts, attempt);
				if (phase == "Search") throw expected;
				if (phase == "Yield") clock.AdvanceTicks(49996);
				return null!;
			}, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler)));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(1, attempts);
			Assert.AreEqual(phase == "Sleep" ? 1 : 0, scheduler.SleepRequests.Count);
			Assert.AreEqual(phase == "Yield" ? 1 : 0, scheduler.YieldCount);
			Assert.AreEqual(0, log.Lines.Count);
		}

		// FDW-E01: injected observation writes a child marker before the real parent log.
		[TestMethod]
		public void OwnedWait_ParentTimingFollowsChildTiming()
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) =>
				{
					hasCandidate = true;
					log.Logger.Write($"[Timing] FileDialogWaiter.NativeOwner Attempt={attempt} Found=False Handles=1 Candidates=0 TotalMs=0");
					clock.AdvanceTicks(50000);
					return null!;
				}, _ => throw new AssertFailedException("Owner must not run"), _ => throw new AssertFailedException("Desktop must not run"), TimeBudget.Start(5000, clock), clock, scheduler));
			Assert.AreEqual(TIMEOUT_MESSAGE, error.Message);
			Assert.AreEqual(2, log.Lines.Count);
			StringAssert.Contains(log.Lines[0], "FileDialogWaiter.NativeOwner Attempt=1");
			StringAssert.Contains(log.Lines[1], "FileDialogWaiter.WaitForFileDialog Result=FAIL");
			assertParent(log, "FAIL", "None", 1, 1, noSleep: true, noOwner: true, noDesktop: true);
		}

		[TestMethod]
		[DataRow(true, "inner")]
		[DataRow(false, "timeSource")]
		public void OwnedWait_SetupFailureLogsZeroAttempts(bool nullScheduler, string parameter)
		{
			using var log = new TestLog();
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var error = Assert.ThrowsExactly<ArgumentNullException>(() => new FileDialogWaiter(log.Logger).WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => throw new AssertFailedException("Native must not run"),
				_ => throw new AssertFailedException("Owner must not run"), _ => throw new AssertFailedException("Desktop must not run"),
				TimeBudget.Start(5000, clock), nullScheduler ? clock : null!, nullScheduler ? null! : scheduler));
			Assert.AreEqual(parameter, error.ParamName);
			Assert.AreEqual(0, scheduler.Events.Count);
			assertParent(log, "FAIL", "None", 0, 0, noSleep: true, noNative: true, noOwner: true, noDesktop: true);
		}

		// FDW-E04: a failed log callback must not change a successful/failed wait.
		[TestMethod]
		[DoNotParallelize]
		[DataRow("None", true)]
		[DataRow("Uninitialized", true)]
		[DataRow("Callback", true)]
		[DataRow("None", false)]
		[DataRow("Uninitialized", false)]
		[DataRow("Callback", false)]
		public void OwnedWait_LoggingDoesNotChangeResult(string mode, bool success)
		{
			using var automation = new UIA2Automation();
			FileDialogElements expected = createElements(automation);
			using var log = new TestLog();
			using var uninitialized = new ScenarioLogger("unused");
			log.Logger.LogWritten += _ => throw new InvalidOperationException("logger callback failed");
			var waiter = mode == "None" ? new FileDialogWaiter() : new FileDialogWaiter(mode == "Callback" ? log.Logger : uninitialized);
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			int attempts = 0;
			Func<FileDialogElements> run = () => waiter.WaitForOwnedFileDialog(
				(int attempt, out bool hasCandidate) => { Assert.AreEqual(++attempts, attempt); hasCandidate = true; clock.AdvanceTicks(60000); return success ? expected : null!; },
				_ => throw new AssertFailedException("Owner must not run"), _ => throw new AssertFailedException("Desktop must not run"), TimeBudget.Start(5000, clock), clock, scheduler);
			if (success) Assert.AreSame(expected, run());
			else Assert.AreEqual(TIMEOUT_MESSAGE, Assert.ThrowsExactly<InvalidOperationException>(() => run()).Message);
			Assert.AreEqual(1, attempts);
			Assert.AreEqual(0, scheduler.Events.Count);
			if (mode == "Callback") assertParent(log, success ? "PASS" : "FAIL", success ? "NativeOwner" : "None", 1, 1, noSleep: true, noOwner: true, noDesktop: true);
		}

		[TestMethod]
		public void PublicArgumentContracts()
		{
			var waiter = new FileDialogWaiter();
			using var session = new GuiSession(null!, null!);
			Assert.AreEqual("logger", Assert.ThrowsExactly<ArgumentNullException>(() => new FileDialogWaiter(null!)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForFileDialog((GuiSession)null!)).ParamName);
			Assert.AreEqual("session", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForFileDialog(null!, null!)).ParamName);
			Assert.AreEqual("owner", Assert.ThrowsExactly<ArgumentNullException>(() => waiter.WaitForFileDialog(session, null!)).ParamName);
		}

		[TestMethod]
		[DoNotParallelize]
		[DataRow("OwnerDescendant", true)]
		[DataRow("OwnerNestedCandidates", true)]
		[DataRow("DesktopDescendant", true)]
		[DataRow("DesktopTopLevel", true)]
		[DataRow("DesktopDescendant", false)]
		[DataRow("DesktopTopLevel", false)]
		public void Wait_RealUiaFileDialogFallback(string mode, bool hasOwner)
		{
			using var ready = new ManualResetEventSlim();

			Forms.Form? ownerForm = null;
			Exception? fixtureError = null;

			IntPtr ownerHandle = IntPtr.Zero;
			IntPtr targetHandle = IntPtr.Zero;
			IntPtr comboHandle = IntPtr.Zero;
			IntPtr outerHandle = IntPtr.Zero;
			IntPtr alternativeHandle = IntPtr.Zero;

			bool ownerRoute = mode.StartsWith("Owner");
			bool topLevel = mode == "DesktopTopLevel";
			bool nested = mode == "OwnerNestedCandidates";

			var uiThread = new Thread(() =>
			{
				try
				{
					using var owner = new Forms.Form
					{
						Text = "RH01 Owner",
						Width = 700,
						Height = 500
					};

					using var otherRoot = new Forms.Form
					{
						Text = "RH01 Other Root",
						Width = 700,
						Height = 500
					};

					using var outer = new Forms.Form
					{
						Text = "RH01 Outer Candidate",
						TopLevel = false,
						Width = 500,
						Height = 350
					};

					using var target = new Forms.Form
					{
						Text = "RH01 File Dialog",
						TopLevel = topLevel,
						Width = 320,
						Height = 200
					};

					using var alternative = new Forms.Form
					{
						Text = "RH01 Alternative File Dialog",
						Width = 320,
						Height = 200
					};

					Forms.ComboBox combo = addFileDialogControls(target);

					ownerForm = owner;
					owner.Show();

					if (topLevel)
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

						if (nested)
						{
							root.Controls.Add(outer);
							outer.Show();
							outer.Controls.Add(target);

							outerHandle = outer.Handle;
						}
						else
						{
							root.Controls.Add(target);
						}

						target.Show();
					}

					if (mode == "DesktopDescendant")
					{
						addFileDialogControls(alternative);
						alternative.Show();

						alternativeHandle = alternative.Handle;
					}

					ownerHandle = owner.Handle;
					targetHandle = target.Handle;
					comboHandle = combo.Handle;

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

				AutomationElement comboElement = session.Automation
					.FromHandle(comboHandle);

				AutomationElement desktop = session.Automation.GetDesktop();

				AutomationElement[] targetDescendants =
					targetElement.FindAllDescendants();

				bool hasEdit = comboElement.FindFirstDescendant(
					cf => cf.ByControlType(ControlType.Edit)) != null;

				bool hasOpenButton = targetDescendants.Any(element =>
					element.Properties.ControlType.ValueOrDefault
						== ControlType.Button &&
					element.Properties.Name.ValueOrDefault
						.StartsWith("Open", StringComparison.OrdinalIgnoreCase));

				bool isDesktopChild = desktop.FindAllChildren(
					cf => cf.ByControlType(ControlType.Window)
						.And(cf.ByProcessId(process.Id)))
					.Any(element =>
						element.Properties.NativeWindowHandle.ValueOrDefault
							== targetHandle);

				int descendantWindowCount = targetDescendants.Count(
					element => element.Properties.ControlType.ValueOrDefault
						== ControlType.Window);

				Console.WriteLine(
					$"Mode={mode} HasOwner={hasOwner} " +
					$"HasEdit={hasEdit} HasOpenButton={hasOpenButton} " +
					$"IsDesktopChild={isDesktopChild} " +
					$"DescendantWindows={descendantWindowCount}");

				Assert.AreEqual(
					ControlType.Window,
					targetElement.Properties.ControlType.ValueOrDefault);

				Assert.IsTrue(hasEdit);
				Assert.IsTrue(hasOpenButton);
				Assert.AreEqual(topLevel, isDesktopChild);
				Assert.AreEqual(0, descendantWindowCount);

				if (nested)
				{
					AutomationElement outerElement = session.Automation
						.FromHandle(outerHandle);

					AutomationElement[] outerDescendants =
						outerElement.FindAllDescendants();

					Assert.IsTrue(outerDescendants.Any(element =>
						element.Properties.ControlType.ValueOrDefault
							== ControlType.Window &&
						element.Properties.NativeWindowHandle.ValueOrDefault
							== targetHandle));

					Console.WriteLine(
						"Outer candidate contains target window.");
				}

				if (alternativeHandle != IntPtr.Zero)
				{
					AutomationElement alternativeElement =
						session.Automation.FromHandle(alternativeHandle);

					Assert.IsTrue(
						alternativeElement.FindAllDescendants().Any(element =>
							element.Properties.ControlType.ValueOrDefault
								== ControlType.ComboBox &&
							element.FindFirstDescendant(
								cf => cf.ByControlType(ControlType.Edit)) != null));

					Console.WriteLine(
						"Alternative top-level candidate exists.");
				}

				using var log = new TestLog();

				var waiter = new FileDialogWaiter(log.Logger);

				FileDialogElements actual = hasOwner
					? waiter.WaitForFileDialog(session, ownerWindow)
					: waiter.WaitForFileDialog(session);

				foreach (string line in log.Lines)
				{
					Console.WriteLine(line);
				}

				Assert.IsNotNull(actual);

				Assert.AreEqual(
					targetHandle,
					actual.Dialog.Properties.NativeWindowHandle.ValueOrDefault);

				Assert.HasCount(1, actual.FileNameComboBoxCandidates);
				Assert.HasCount(1, actual.FileNameEdits);

				Assert.AreEqual(
					comboHandle,
					actual.FileNameComboBoxCandidates[0]
						.Properties.NativeWindowHandle.ValueOrDefault);

				Assert.AreEqual(
					ControlType.Edit,
					actual.FileNameEdits[0]
						.Properties.ControlType.ValueOrDefault);

				Assert.IsTrue(actual.Descendants.Any(element =>
					element.Properties.NativeWindowHandle.ValueOrDefault
						== comboHandle));

				Assert.IsTrue(actual.Descendants.Any(element =>
					element.Properties.ControlType.ValueOrDefault
						== ControlType.Button &&
					element.Properties.Name.ValueOrDefault
						.StartsWith("Open", StringComparison.OrdinalIgnoreCase)));

				string[] parentLines = log.Lines.Where(line =>
					line.Contains(
						"[Timing] FileDialogWaiter.WaitForFileDialog "))
					.ToArray();

				if (hasOwner)
				{
					string expectedRoute = ownerRoute
						? "OwnerDescendant"
						: "Desktop";

					Assert.HasCount(1, parentLines);

					Assert.IsTrue(parentLines[0].Contains(
						$"Result=PASS Route={expectedRoute} "));

					if (ownerRoute)
					{
						Assert.IsTrue(
							parentLines[0].Contains("DesktopMs=0"));
					}
				}
				else
				{
					Assert.HasCount(0, parentLines);
				}

				Console.WriteLine(
					"File dialog and cached controls verified.");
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

		private static Forms.ComboBox addFileDialogControls(Forms.Form form)
		{
			var combo = new Forms.ComboBox
			{
				Name = "FileNameComboBox",
				DropDownStyle = Forms.ComboBoxStyle.DropDown,
				Text = "RH01-Test.mitama.json",
				Left = 10,
				Top = 20,
				Width = 240
			};

			var button = new Forms.Button
			{
				Name = "OpenButton",
				Text = "Open",
				Left = 10,
				Top = 60,
				Width = 100
			};

			form.Controls.Add(combo);
			form.Controls.Add(button);

			return combo;
		}

		private static FileDialogElements createElements(UIA2Automation automation)
		{
			Window token = automation.GetDesktop().AsWindow();
			Assert.IsNotNull(token);
			return new FileDialogElements(token, new AutomationElement[] { token }, new AutomationElement[] { token }, new AutomationElement[] { token });
		}

		private static void assertParent(TestLog log, string result, string route, int attempts, int candidateAttempts,
			bool noSleep = false, bool noNative = false, bool noOwner = false, bool noDesktop = false)
		{
			string[] lines = log.Lines.Where(x => x.Contains("[Timing] FileDialogWaiter.WaitForFileDialog ")).ToArray();
			Assert.AreEqual(1, lines.Length);
			Match match = Regex.Match(lines[0], @"^\[\d{2}:\d{2}:\d{2}\.\d{3}\] \[Timing\] FileDialogWaiter\.WaitForFileDialog Result=(PASS|FAIL) Route=(NativeOwner|OwnerDescendant|Desktop|None) Attempts=(\d+) NativeCandidateAttempts=(\d+) TotalMs=(\d+) NativeOwnerMs=(\d+) OwnerDescendantMs=(\d+) DesktopMs=(\d+) SleepMs=(\d+) OtherMs=(\d+)$");
			Assert.IsTrue(match.Success, lines[0]);
			Assert.AreEqual(result, match.Groups[1].Value);
			Assert.AreEqual(route, match.Groups[2].Value);
			Assert.AreEqual((long)attempts, number(3));
			Assert.AreEqual((long)candidateAttempts, number(4));
			Assert.AreEqual(number(5), number(6) + number(7) + number(8) + number(9) + number(10));
			// The log uses a real Stopwatch, not the fake time source.
			if (noNative) Assert.AreEqual(0L, number(6));
			if (noOwner) Assert.AreEqual(0L, number(7));
			if (noDesktop) Assert.AreEqual(0L, number(8));
			if (noSleep) Assert.AreEqual(0L, number(9));
			long number(int group) => long.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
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
					Logger.ScenarioValidationStarted("FileDialogWaiter_Test.scenario");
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
				try { Logger.Dispose(); }
				finally { mDirectory.Dispose(); }
			}
		}
	}
}
