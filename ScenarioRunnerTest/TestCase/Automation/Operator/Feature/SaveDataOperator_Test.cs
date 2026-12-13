using ScenarioRunner.Automation.Operator.Feature;
using ScenarioRunner.Waiting;
using ScenarioRunnerTest.TestUtil;
using ScenarioRunnerTest.TestUtil.Waiting;

namespace ScenarioRunnerTest.TestCase.Automation.Operator.Feature
{
	[TestClass]
	public class SaveDataOperator_Test
	{
		private const string EXPECTED_PATH = @"C:\Temp\Save.mitama.json";

		// SW-04: exact / ordinal case-insensitive / later match / late success.
		[TestMethod]
		[DataRow(false, 1, false)]
		[DataRow(true, 1, false)]
		[DataRow(true, 3, false)]
		[DataRow(true, 1, true)]
		public void WaitForFilePath_StopsOnFirstMatch(bool differentCase, int successAttempt, bool late)
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			int attempts = 0;
			SaveDataOperator.WaitForFilePath(() =>
			{
				attempts++;
				if (attempts != successAttempt)
				{
					return EXPECTED_PATH + " ";
				}
				if (late)
				{
					clock.AdvanceTicks(60000);
				}
				return differentCase ? EXPECTED_PATH.ToLowerInvariant() : EXPECTED_PATH;
			}, EXPECTED_PATH, TimeBudget.Start(5000, clock), waiter);
			Assert.AreEqual(successAttempt, attempts);
			CollectionAssert.AreEqual(Enumerable.Repeat(100, successAttempt - 1).ToArray(), scheduler.SleepRequests.ToArray());
		}

		// SW-05: no extra GetText call for diagnostics, including the zero-trial path.
		[TestMethod]
		[DataRow(false, "wrong-path", "wrong-path")]
		[DataRow(false, "", "")]
		[DataRow(false, "C:/Temp/Save.mitama.json", "C:/Temp/Save.mitama.json")]
		[DataRow(true, "", "<not observed>")]
		public void WaitForFilePath_TimeoutUsesLastObservation(bool expired, string lastValue, string expectedActual)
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
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => SaveDataOperator.WaitForFilePath(() =>
			{
				if (++attempts == 1)
				{
					return "first-mismatch";
				}
				clock.AdvanceTicks(49000);
				return lastValue;
			}, EXPECTED_PATH, budget, waiter));
			Assert.AreEqual($"SaveData file path was not selected correctly within 5000 ms. Expected={EXPECTED_PATH}, Actual={expectedActual}", error.Message);
			Assert.AreEqual(expired ? 0 : 2, attempts);
			CollectionAssert.AreEqual(expired ? Array.Empty<int>() : new[] { 100 }, scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		public void WaitForFilePath_ObservationExceptionIsPropagated()
		{
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			var waiter = new PollingWaiter(clock, scheduler);
			var expected = new InvalidOperationException("GetText failed");
			var actual = Assert.ThrowsExactly<InvalidOperationException>(() => SaveDataOperator.WaitForFilePath(() =>
			{
				clock.AdvanceTicks(60000);
				throw expected;
			}, EXPECTED_PATH, TimeBudget.Start(5000, clock), waiter));
			Assert.AreSame(expected, actual);
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}

		// SW-06: actual File.Exists, with no added size/readability requirements.
		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void WaitForFileCreated_ExistingFileIncludingEmptyAndLockedSucceeds(bool empty)
		{
			using var directory = new TemporaryDirectory();
			string path = Path.Combine(directory.Path, "result.json");
			using var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
			if (!empty)
			{
				file.WriteByte(42);
				file.Flush();
			}
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			SaveDataOperator.WaitForFileCreated(path, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			Assert.AreEqual(0, scheduler.SleepRequests.Count);
		}

		[TestMethod]
		public void WaitForFileCreated_FileAppearsAfterFirstSleep()
		{
			using var directory = new TemporaryDirectory();
			string path = Path.Combine(directory.Path, "result.json");
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			scheduler.SleepAction = milliseconds =>
			{
				File.WriteAllBytes(path, Array.Empty<byte>());
				clock.AdvanceTicks(milliseconds * 10L);
			};
			SaveDataOperator.WaitForFileCreated(path, TimeBudget.Start(5000, clock), new PollingWaiter(clock, scheduler));
			CollectionAssert.AreEqual(new[] { 100 }, scheduler.SleepRequests.ToArray());
		}

		[TestMethod]
		[DataRow(false, false)]
		[DataRow(true, false)]
		[DataRow(true, true)]
		public void WaitForFileCreated_MissingOrExpiredThrows(bool expired, bool exists)
		{
			using var directory = new TemporaryDirectory();
			string path = Path.Combine(directory.Path, "result.json");
			if (exists)
			{
				File.WriteAllBytes(path, Array.Empty<byte>());
			}
			var clock = new FakeTimeSource();
			var scheduler = new FakeWaitScheduler(clock);
			TimeBudget budget = TimeBudget.Start(5000, clock);
			if (expired)
			{
				clock.AdvanceTicks(50000);
			}
			var error = Assert.ThrowsExactly<InvalidOperationException>(() => SaveDataOperator.WaitForFileCreated(path, budget, new PollingWaiter(clock, scheduler)));
			Assert.AreEqual($"Saved file was not created within 5000 ms: {path}", error.Message);
			CollectionAssert.AreEqual(expired ? Array.Empty<int>() : Enumerable.Repeat(100, 50).ToArray(), scheduler.SleepRequests.ToArray());
		}
	}
}
