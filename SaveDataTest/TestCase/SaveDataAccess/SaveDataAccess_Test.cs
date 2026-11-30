using SaveData.Access;
using SaveData.Model;
using SaveDataTest.TestCommon;

namespace SaveDataTest.TestCase
{
	[TestClass]
	public class SaveDataAccess_Test
	{
		[TestMethod]
		public void LoadMitamaSet_V1()
		{
			using (var directory = new TemporaryTestDirectory())
			{
				string filePath = directory.WriteFile("V1.mitama.json", SaveDataTestData.V1_MITAMA_SET_JSON);

				MitamaSetSaveData actual = SaveDataAccess.LoadMitamaSet(filePath);
				MitamaSetSaveData expected = SaveDataTestData.CreateMitamaSet("TwoSet");

				TestAssert.AreEqual(expected, actual);
			}
		}

		[TestMethod]
		public void LoadBuild_V1()
		{
			using (var directory = new TemporaryTestDirectory())
			{
				string filePath = directory.WriteFile("V1.build.json", SaveDataTestData.V1_BUILD_JSON);

				BuildSaveData actual = SaveDataAccess.LoadBuild(filePath);
				BuildSaveData expected = SaveDataTestData.CreateBuild("TwoSet");

				TestAssert.AreEqual(expected, actual);
			}
		}

		[TestMethod]
		public void LoadSnapshot_V1()
		{
			using (var directory = new TemporaryTestDirectory())
			{
				string filePath = directory.WriteFile("V1.snapshot.json", SaveDataTestData.V1_SNAPSHOT_JSON);

				CalculationSnapshotSaveData actual = SaveDataAccess.LoadSnapshot(filePath);
				CalculationSnapshotSaveData expected = SaveDataTestData.CreateSnapshot("TwoSet");

				TestAssert.AreEqual(expected, actual);
			}
		}

		[TestMethod]
		public void SaveLoadMitamaSet_CurrentVersion()
		{
			foreach (string mode in new[] { "TwoSet", "SixSet" })
			{
				using (var directory = new TemporaryTestDirectory())
				{
					string filePath = directory.GetFilePath("Current.mitama.json");
					MitamaSetSaveData expected = SaveDataTestData.CreateMitamaSet(mode);

					SaveDataAccess.SaveMitamaSet(filePath, expected);
					Assert.AreEqual(3, JsonDataAccess.GetVersion(JsonDataAccess.ReadText(filePath)));
					MitamaSetSaveData actual = SaveDataAccess.LoadMitamaSet(filePath);

					TestAssert.AreEqual(expected, actual);
				}
			}
		}

		[TestMethod]
		public void SaveLoadBuild_CurrentVersion()
		{
			foreach (string mode in new[] { "TwoSet", "SixSet" })
			{
				using (var directory = new TemporaryTestDirectory())
				{
					string filePath = directory.GetFilePath("Current.build.json");
					BuildSaveData expected = SaveDataTestData.CreateBuild(mode);

					SaveDataAccess.SaveBuild(filePath, expected);
					Assert.AreEqual(3, JsonDataAccess.GetVersion(JsonDataAccess.ReadText(filePath)));
					BuildSaveData actual = SaveDataAccess.LoadBuild(filePath);

					TestAssert.AreEqual(expected, actual);
				}
			}
		}

		[TestMethod]
		public void SaveLoadSnapshot_CurrentVersion()
		{
			foreach (string mode in new[] { "TwoSet", "SixSet" })
			{
				using (var directory = new TemporaryTestDirectory())
				{
					string filePath = directory.GetFilePath("Current.snapshot.json");
					CalculationSnapshotSaveData expected = SaveDataTestData.CreateSnapshot(mode);

					SaveDataAccess.SaveSnapshot(filePath, expected);
					Assert.AreEqual(3, JsonDataAccess.GetVersion(JsonDataAccess.ReadText(filePath)));
					CalculationSnapshotSaveData actual = SaveDataAccess.LoadSnapshot(filePath);

					TestAssert.AreEqual(expected, actual);
				}
			}
		}

		[TestMethod]
		public void LoadMitamaSet_V3MissingModeDoesNotDefault()
		{
			using (var directory = new TemporaryTestDirectory())
			{
				string json = @"{
  ""Version"": 3,
  ""Data"": {
    ""Mitamas"": [],
    ""SetEffects"": [],
    ""UniqueEffects"": []
  }
}";
				string filePath = directory.WriteFile("MissingMode.mitama.json", json);

				MitamaSetSaveData actual = SaveDataAccess.LoadMitamaSet(filePath);

				Assert.IsNull(actual.SetEffectMode);
			}
		}

		[TestMethod]
		public void LoadMitamaSet_FutureVersion()
		{
			using (var directory = new TemporaryTestDirectory())
			{
				string filePath = directory.WriteFile("Future.mitama.json", SaveDataTestData.FUTURE_VERSION_MITAMA_SET_JSON);

				bool exceptionThrown = false;

				try
				{
					SaveDataAccess.LoadMitamaSet(filePath);
				}
				catch (NotSupportedException)
				{
					exceptionThrown = true;
				}

				Assert.IsTrue(exceptionThrown);
			}
		}
	}
}
