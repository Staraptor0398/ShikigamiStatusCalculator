using Gui.ControlSet;
using Gui.Form.Control;
using Gui.Function;
using Gui.Logging;
using Gui.Model;
using Gui.Operator;
using GuiTest.TestUtil;
using System;
using System.Linq;
using System.Windows.Forms;

namespace GuiTest.TestCase
{
	[TestClass]
	[DoNotParallelize]
	public class CalculationResultFunction_Test
	{

		[TestMethod]
		public void InvalidateWhileDirtyChangeSuppressed()
		{
			StaTestRunner.Run(() =>
			{
				using (var mitamaTextBox = new TextBox())
				using (var finalTextBox = new TextBox())
				using (var shikigamiComboBox = new ComboBox())
				using (var rarityComboBox = new ComboBox())
				using (var baseStatsTextBox = new TextBox())
				{
					var tracker = new PerformanceTracker();
					var comboBoxOperator = new ComboBoxOperator(tracker);

					var shikigamiControls = new ShikigamiSelectionControlSet(shikigamiComboBox, rarityComboBox, baseStatsTextBox);

					var shikigamiOperator = new ShikigamiSelectionOperator(shikigamiControls, comboBoxOperator, tracker);

					var resultControls = new CalculationResultControlSet(mitamaTextBox, finalTextBox);

					var resultOperator = new CalculationResultOperator(resultControls);

					bool suppressDirty = true;
					int updateSaveButtonCount = 0;

					var function = new CalculationResultFunction(resultOperator, shikigamiOperator, () => suppressDirty, source => updateSaveButtonCount++);

					// 正常な計算終了後のClean状態を再現
					var calculationResult = new CalculationResultDto();

					function.SetResult(calculationResult);
					function.MarkClean();

					mitamaTextBox.Text = "Previous Mitama Status";
					finalTextBox.Text = "Previous Final Status";

					Assert.IsTrue(function.CanSaveCalculationSnapshot());
					Assert.AreSame(calculationResult, function.LastCalculationResult);

					// LOADING中は通常のDirty変更が抑制される
					function.MarkDirty();

					Assert.IsTrue(function.CanSaveCalculationSnapshot());
					Assert.AreSame(calculationResult, function.LastCalculationResult);

					Assert.AreEqual("Previous Mitama Status", mitamaTextBox.Text);
					Assert.AreEqual("Previous Final Status", finalTextBox.Text);

					// LOADING中でも強制無効化は実行される
					function.Invalidate();

					Assert.IsFalse(function.CanSaveCalculationSnapshot());
					Assert.IsNull(function.LastCalculationResult);

					Assert.AreEqual("", mitamaTextBox.Text);
					Assert.AreEqual("", finalTextBox.Text);

					// 強制無効化自体は保存ボタン更新処理を呼ばない
					Assert.AreEqual(0, updateSaveButtonCount);

					// LOADING終了後もSnapshot保存不可を維持
					suppressDirty = false;

					Assert.IsFalse(function.CanSaveCalculationSnapshot());
				}
			});
		}

		[TestMethod]
		public void SetEffectModeChangeMarksCleanResultDirty()
		{
			StaTestRunner.Run(() =>
			{
				using (var mitamaTextBox = new TextBox())
				using (var finalTextBox = new TextBox())
				using (var shikigamiComboBox = new ComboBox())
				using (var rarityComboBox = new ComboBox())
				using (var baseStatsTextBox = new TextBox())
				using (var radioPanel = new Panel())
				{
					var tracker = new PerformanceTracker();
					var comboBoxOperator = new ComboBoxOperator(tracker);
					var shikigamiControls = new ShikigamiSelectionControlSet(
						shikigamiComboBox,
						rarityComboBox,
						baseStatsTextBox);
					var shikigamiOperator = new ShikigamiSelectionOperator(shikigamiControls, comboBoxOperator, tracker);
					var resultOperator = new CalculationResultOperator(
						new CalculationResultControlSet(mitamaTextBox, finalTextBox));

					bool suppressDirty = false;
					int saveButtonUpdateCount = 0;
					var resultFunction = new CalculationResultFunction(
						resultOperator,
						shikigamiOperator,
						() => suppressDirty,
						source => saveButtonUpdateCount++);

					RadioButton twoSetRadioButton = new RadioButton { Checked = true };
					RadioButton sixSetRadioButton = new RadioButton();
					radioPanel.Controls.Add(twoSetRadioButton);
					radioPanel.Controls.Add(sixSetRadioButton);

					ComboBox[] setEffectComboBoxes = Enumerable.Range(0, 3).Select(_ => new ComboBox()).ToArray();
					ComboBox[] uniqueEffectComboBoxes = Enumerable.Range(0, 6).Select(_ => new ComboBox()).ToArray();

					try
					{
						var controls = new MitamaInputControlSet(
							Array.Empty<MitamaSlotInputControl>(),
							setEffectComboBoxes,
							uniqueEffectComboBoxes,
							twoSetRadioButton,
							sixSetRadioButton);
						var inputOperator = new MitamaInputOperator(controls, comboBoxOperator, tracker);
						var inputFunction = new MitamaInputFunction(
							inputOperator,
							tracker,
							resultFunction.MarkDirty,
							() => suppressDirty);

						inputOperator.InitializeSetEffectComboBoxes();
						inputOperator.InitializeUniqueEffectComboBoxes();
						inputFunction.RegisterInputChangedEvents();

						resultFunction.SetResult(new CalculationResultDto());
						resultFunction.MarkClean();

						Assert.IsTrue(resultFunction.CanSaveCalculationSnapshot());

						sixSetRadioButton.Checked = true;

						Assert.IsFalse(resultFunction.CanSaveCalculationSnapshot());
						Assert.AreEqual(1, saveButtonUpdateCount);

						inputFunction.SetSetEffectMode(SetEffectMode.TwoSet);

						Assert.IsFalse(resultFunction.CanSaveCalculationSnapshot());
						Assert.AreEqual(2, saveButtonUpdateCount);

						resultFunction.MarkClean();

						Assert.IsTrue(resultFunction.CanSaveCalculationSnapshot());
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
				}
			});
		}
	}
}
