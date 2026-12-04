using Gui.Definition;
using Gui.Form.Control;
using Gui.Model;
using Gui.Validation;
using GuiTest.TestUtil;
using System;
using System.Linq;
using System.Windows.Forms;

namespace GuiTest.TestCase
{
	[TestClass]
	[DoNotParallelize]
	public class SaveDataInputModelValidator_Test
	{
		[TestMethod]
		public void ValidatesEffectsAccordingToInputModelModeWithoutChangingUi()
		{
			StaTestRunner.Run(() =>
			{
				ComboBox[] setEffectComboBoxes = Enumerable.Range(0, 3).Select(_ => new ComboBox()).ToArray();
				ComboBox[] uniqueEffectComboBoxes = Enumerable.Range(0, 6).Select(_ => new ComboBox()).ToArray();

				try
				{
					foreach (ComboBox comboBox in setEffectComboBoxes)
					{
						comboBox.Items.Add("UI mode candidate");
					}

					MitamaSetInputModel twoSetInput = createInputModel(SetEffectMode.TwoSet);
					twoSetInput.SetEffects[0].Stat.Type = DisplayText.CRITICAL_RATE;
					twoSetInput.SetEffects[1].Stat.Type = DisplayText.ADDITIONAL_ATTACK_RATE;
					twoSetInput.UniqueEffects[0].Stat.Type = DisplayText.EFFECT_HIT;

					validate(twoSetInput, setEffectComboBoxes, uniqueEffectComboBoxes);

					MitamaSetInputModel sixSetInput = createInputModel(SetEffectMode.SixSet);
					sixSetInput.SetEffects[0].Stat.Type = DisplayText.SPEED;

					validate(sixSetInput, setEffectComboBoxes, uniqueEffectComboBoxes);
					validate(twoSetInput, setEffectComboBoxes, uniqueEffectComboBoxes);

					sixSetInput.SetEffects[1].Stat.Type = DisplayText.CRITICAL_RATE;
					Assert.ThrowsExactly<InvalidOperationException>(
						() => validate(sixSetInput, setEffectComboBoxes, uniqueEffectComboBoxes));
					sixSetInput.SetEffects[1].Stat.Type = "";
					sixSetInput.SetEffects[2].Stat.Type = DisplayText.CRITICAL_RATE;
					Assert.ThrowsExactly<InvalidOperationException>(
						() => validate(sixSetInput, setEffectComboBoxes, uniqueEffectComboBoxes));
					sixSetInput.SetEffects[2].Stat.Type = "";
					sixSetInput.UniqueEffects[0].Stat.Type = DisplayText.EFFECT_HIT;
					Assert.ThrowsExactly<InvalidOperationException>(
						() => validate(sixSetInput, setEffectComboBoxes, uniqueEffectComboBoxes));

					sixSetInput.UniqueEffects[0].Stat.Type = DisplayText.NONE;
					sixSetInput.SetEffects[1].Stat.Type = DisplayText.NONE;
					validate(sixSetInput, setEffectComboBoxes, uniqueEffectComboBoxes);

					twoSetInput.SetEffects[0].Stat.Type = DisplayText.SPEED;
					Assert.ThrowsExactly<InvalidOperationException>(
						() => validate(twoSetInput, setEffectComboBoxes, uniqueEffectComboBoxes));

					twoSetInput.SetEffectMode = (SetEffectMode)int.MaxValue;
					Assert.ThrowsExactly<InvalidOperationException>(
						() => validate(twoSetInput, setEffectComboBoxes, uniqueEffectComboBoxes));

					foreach (ComboBox comboBox in setEffectComboBoxes)
					{
						CollectionAssert.AreEqual(new[] { "UI mode candidate" }, comboBox.Items.Cast<string>().ToArray());
					}

					MitamaSetInputModel shortLists = new MitamaSetInputModel();
					validate(shortLists, setEffectComboBoxes, uniqueEffectComboBoxes);
				}
				finally
				{
					foreach (ComboBox comboBox in setEffectComboBoxes)
					{
						comboBox.Dispose();
					}

					foreach (ComboBox comboBox in uniqueEffectComboBoxes)
					{
						comboBox.Dispose();
					}
				}
			});
		}

		private static void validate(
			MitamaSetInputModel inputModel,
			ComboBox[] setEffectComboBoxes,
			ComboBox[] uniqueEffectComboBoxes)
		{
			SaveDataInputModelValidator.Validate(
				inputModel,
				Array.Empty<MitamaSlotInputControl>(),
				setEffectComboBoxes,
				uniqueEffectComboBoxes);
		}

		private static MitamaSetInputModel createInputModel(SetEffectMode mode)
		{
			var inputModel = new MitamaSetInputModel
			{
				SetEffectMode = mode
			};

			for (int i = 0; i < 3; i++)
			{
				inputModel.SetEffects.Add(createUnselectedEffect());
			}

			for (int i = 0; i < 6; i++)
			{
				inputModel.UniqueEffects.Add(createUnselectedEffect());
			}

			return inputModel;
		}

		private static SetEffectInputModel createUnselectedEffect()
		{
			return new SetEffectInputModel
			{
				Stat = new StatValueInputModel
				{
					Type = DisplayText.NONE,
					ValueText = "0"
				}
			};
		}
	}
}
