using SaveData.Access;
using SaveData.Definition;
using SaveData.Migration;
using SaveData.Model;
using SaveData.Model.File;
using System;
using SaveDataTest.TestCommon;

namespace SaveDataTest.TestCase
{
	[TestClass]
	public class SaveDataMigrator_Test
	{
		[TestMethod]
		public void MigrateMitamaSet_V1ToV2()
		{
			string json = SaveDataTestData.V1_MITAMA_SET_JSON;

			SaveDataVersion version2 = new SaveDataVersion(SaveDataType.MitamaSet, 2);
			string migrated = SaveDataMigrator.Migrate(json, version2, 1);
			SaveDataFile<MitamaSetSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<MitamaSetSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(2, actualFile.Version);

			MitamaSetSaveData expected = SaveDataTestData.CreateMitamaSet(null!);

			TestAssert.AreEqual(expected, actualFile.Data);
		}

		[TestMethod]
		public void MigrateMitamaSet_V2ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V2_MITAMA_SET_JSON, SaveDataVersionDefinition.MitamaSet, 2);
			SaveDataFile<MitamaSetSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<MitamaSetSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateMitamaSet("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void MigrateBuild_V2ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V2_BUILD_JSON, SaveDataVersionDefinition.Build, 2);
			SaveDataFile<BuildSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<BuildSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateBuild("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void MigrateSnapshot_V2ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V2_SNAPSHOT_JSON, SaveDataVersionDefinition.CalculationSnapshot, 2);
			SaveDataFile<CalculationSnapshotSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<CalculationSnapshotSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateSnapshot("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void MigrateMitamaSet_V1ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V1_MITAMA_SET_JSON, SaveDataVersionDefinition.MitamaSet, 1);
			SaveDataFile<MitamaSetSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<MitamaSetSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateMitamaSet("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void MigrateBuild_V1ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V1_BUILD_JSON, SaveDataVersionDefinition.Build, 1);
			SaveDataFile<BuildSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<BuildSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateBuild("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void MigrateSnapshot_V1ToV3()
		{
			string migrated = SaveDataMigrator.Migrate(SaveDataTestData.V1_SNAPSHOT_JSON, SaveDataVersionDefinition.CalculationSnapshot, 1);
			SaveDataFile<CalculationSnapshotSaveData> actualFile = JsonDataAccess.Deserialize<SaveDataFile<CalculationSnapshotSaveData>>(migrated);

			Assert.IsNotNull(actualFile);
			Assert.AreEqual(3, actualFile.Version);
			TestAssert.AreEqual(SaveDataTestData.CreateSnapshot("TwoSet"), actualFile.Data);
		}

		[TestMethod]
		public void Migrate_NullRoot()
		{
			string actual = SaveDataMigrator.Migrate(null, SaveDataVersionDefinition.MitamaSet, 1);

			Assert.IsNull(actual);
		}

		[TestMethod]
		public void Migrate_NullTargetVersion()
		{
			string json = SaveDataTestData.V1_MITAMA_SET_JSON;

			bool exceptionThrown = false;

			try
			{
				SaveDataMigrator.Migrate(json, null, 1);
			}
			catch (ArgumentNullException)
			{
				exceptionThrown = true;
			}

			Assert.IsTrue(exceptionThrown);
		}

		[TestMethod]
		public void Migrate_Downgrade()
		{
			string json = SaveDataTestData.V1_MITAMA_SET_JSON;

			bool exceptionThrown = false;

			try
			{
				SaveDataMigrator.Migrate(json, SaveDataVersionDefinition.MitamaSet, 4);
			}
			catch (NotSupportedException)
			{
				exceptionThrown = true;
			}

			Assert.IsTrue(exceptionThrown);
		}

		[TestMethod]
		public void Migrate_UnsupportedSourceVersion()
		{
			string json = SaveDataTestData.V1_MITAMA_SET_JSON;

			bool exceptionThrown = false;

			try
			{
				SaveDataMigrator.Migrate(json, SaveDataVersionDefinition.MitamaSet, 0);
			}
			catch (NotSupportedException)
			{
				exceptionThrown = true;
			}

			Assert.IsTrue(exceptionThrown);
		}
	}
}
