using Gui.Converter;
using Gui.Definition;
using Gui.Model;
using GuiTest.TestCommon;
using GuiTest.TestData;
using GuiTest.TestData.Converter;
using GuiTest.TestData.Model;
using SaveData.Model;

namespace GuiTest.TestCase
{
	[TestClass]
	public class MitamaSetConverter_Test
	{
		[TestMethod]
		public void NewInputModelUsesTwoSetMode()
		{
			MitamaSetInputModel inputModel = new MitamaSetInputModel();

			Assert.AreEqual(SetEffectMode.TwoSet, inputModel.SetEffectMode);
		}

		[TestMethod]
		public void DtoToSaveData()
		{
			MitamaSetSaveData source = TestDataLoader.LoadValidMitamaSet();
			MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(source);
			MitamaSetDto dto = MitamaSetConverter.ToDto(inputModel);

			MitamaSetTestData expected = GuiTestDataConverter.ToTestData(dto);

			MitamaSetSaveData saveData = MitamaSetConverter.ToSaveData(dto);

			MitamaSetTestData actual = GuiTestDataConverter.ToTestData(saveData);

			TestAssert.AreEqual(expected, actual);

			for (int i = 0; i < saveData.Mitamas.Count; i++)
			{
				Assert.AreEqual(i + 1, saveData.Mitamas[i].Slot);
			}
		}

		[TestMethod]
		public void InputModelToSaveData()
		{
			MitamaSetSaveData source = TestDataLoader.LoadValidMitamaSet();
			MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(source);

			MitamaSetTestData expected = GuiTestDataConverter.ToTestData(inputModel);

			MitamaSetSaveData saveData = MitamaSetConverter.ToSaveData(inputModel);

			MitamaSetTestData actual = GuiTestDataConverter.ToTestData(saveData);

			TestAssert.AreEqual(expected, actual);

			for (int i = 0; i < saveData.Mitamas.Count; i++)
			{
				Assert.AreEqual(i + 1, saveData.Mitamas[i].Slot);
			}
		}

		[TestMethod]
		public void InputModelToDto()
		{
			MitamaSetSaveData saveData = TestDataLoader.LoadValidMitamaSet();
			MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(saveData);

			MitamaSetTestData expected = GuiTestDataConverter.ToTestData(inputModel);

			MitamaSetDto dto = MitamaSetConverter.ToDto(inputModel);

			MitamaSetTestData actual = GuiTestDataConverter.ToTestData(dto);

			TestAssert.AreEqual(expected, actual);
		}

		[TestMethod]
		public void SaveDataToInputModel()
		{
			MitamaSetSaveData saveData = TestDataLoader.LoadValidMitamaSet();

			MitamaSetTestData expected = GuiTestDataConverter.ToTestData(saveData);

			MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(saveData);

			MitamaSetTestData actual = GuiTestDataConverter.ToTestData(inputModel);

			TestAssert.AreEqual(expected, actual);
		}

		[TestMethod]
		public void InputModelToSaveDataPreservesSetEffectMode()
		{
			foreach (SetEffectMode mode in new[] { SetEffectMode.TwoSet, SetEffectMode.SixSet })
			{
				MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(TestDataLoader.LoadValidMitamaSet());
				inputModel.SetEffectMode = mode;

				MitamaSetSaveData saveData = MitamaSetConverter.ToSaveData(inputModel);

				Assert.AreEqual(mode.ToString(), saveData.SetEffectMode);
				TestAssert.AreEqual(
					GuiTestDataConverter.ToTestData(inputModel),
					GuiTestDataConverter.ToTestData(saveData));
			}
		}

		[TestMethod]
		public void InputModelToSaveDataRejectsUndefinedSetEffectMode()
		{
			MitamaSetInputModel inputModel = new MitamaSetInputModel
			{
				SetEffectMode = (SetEffectMode)int.MaxValue
			};

			assertExceptionThrown<ArgumentOutOfRangeException>(
				() => MitamaSetConverter.ToSaveData(inputModel));
		}

		[TestMethod]
		public void SaveDataToInputModelPreservesSetEffectMode()
		{
			foreach (SetEffectMode mode in new[] { SetEffectMode.TwoSet, SetEffectMode.SixSet })
			{
				MitamaSetSaveData saveData = TestDataLoader.LoadValidMitamaSet();
				saveData.SetEffectMode = mode.ToString();

				MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(saveData);

				Assert.AreEqual(mode, inputModel.SetEffectMode);
				TestAssert.AreEqual(
					GuiTestDataConverter.ToTestData(saveData),
					GuiTestDataConverter.ToTestData(inputModel));
			}
		}

		[TestMethod]
		public void SaveDataToInputModelRejectsInvalidSetEffectMode()
		{
			string[] invalidModes = { null!, "", "Unknown", "1", "twoset", "TwoSet ", " SixSet" };

			foreach (string mode in invalidModes)
			{
				MitamaSetSaveData saveData = TestDataLoader.LoadValidMitamaSet();
				saveData.SetEffectMode = mode;

				assertExceptionThrown<FormatException>(
					() => MitamaSetConverter.ToInputModel(saveData),
					$"Expected mode '{mode}' to be rejected.");
			}
		}

		[TestMethod]
		public void InputModelSaveDataRoundTripPreservesSetEffectModeAndEffects()
		{
			foreach (SetEffectMode mode in new[] { SetEffectMode.TwoSet, SetEffectMode.SixSet })
			{
				MitamaSetInputModel source = MitamaSetConverter.ToInputModel(TestDataLoader.LoadValidMitamaSet());
				source.SetEffectMode = mode;

				MitamaSetSaveData saveData = MitamaSetConverter.ToSaveData(source);
				MitamaSetInputModel actual = MitamaSetConverter.ToInputModel(saveData);

				Assert.AreEqual(mode, actual.SetEffectMode);
				TestAssert.AreEqual(
					GuiTestDataConverter.ToTestData(source),
					GuiTestDataConverter.ToTestData(actual));
			}
		}

		[TestMethod]
		public void SixSetEffectValuesArePassedToDtoUnchanged()
		{
			MitamaSetInputModel inputModel = MitamaSetConverter.ToInputModel(TestDataLoader.LoadValidMitamaSet());
			inputModel.SetEffectMode = SetEffectMode.SixSet;
			inputModel.SetEffects[0].Stat.Type = DisplayText.SPEED;
			inputModel.SetEffects[0].Stat.ValueText = "50.0";

			MitamaSetDto dto = MitamaSetConverter.ToDto(inputModel);

			Assert.AreEqual(50.0, dto.SetEffects[0].Stat.Value);
		}

		private static void assertExceptionThrown<TException>(Action action, string? message = null)
			where TException : Exception
		{
			bool exceptionThrown = false;

			try
			{
				action();
			}
			catch (TException)
			{
				exceptionThrown = true;
			}

			Assert.IsTrue(exceptionThrown, message);
		}

	}
}
