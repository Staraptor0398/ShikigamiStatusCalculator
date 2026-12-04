using Gui.ControlSet;
using Gui.Definition;
using Gui.Function;
using Gui.Form.Control;
using Gui.Logging;
using Gui.Model;
using Gui.Operator;
using Gui.Resolver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GuiTest.TestCase
{
	[TestClass]
	public class MitamaEffectValueResolver_Test
	{
		private static readonly KeyValuePair<string, double>[] mExpectedSetEffects =
		{
			new KeyValuePair<string, double>(DisplayText.NONE, 0.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_DAMAGE, 20.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_HIT, 15.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_RESIST, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_ATTACK_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_HP_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_DEFENSE_RATE, 30.0)
		};

		private static readonly KeyValuePair<string, double>[] mExpectedSixSetEffects =
		{
			new KeyValuePair<string, double>(DisplayText.NONE, 0.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_RATE, 75.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_DAMAGE, 60.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_HIT, 90.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_RESIST, 90.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_ATTACK_RATE, 75.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_HP_RATE, 75.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_DEFENSE_RATE, 120.0),
			new KeyValuePair<string, double>(DisplayText.SPEED, 50.0)
		};

		private static readonly KeyValuePair<string, double>[] mExpectedUniqueEffects =
		{
			new KeyValuePair<string, double>(DisplayText.NONE, 0.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_HIT, 8.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_RESIST, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_ATTACK_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_HP_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_DEFENSE_RATE, 16.0)
		};

		[TestMethod]
		public void SetEffectCandidatesAndValues()
		{
			Assert.HasCount(mExpectedSetEffects.Length, MitamaEffectValueDefinition.SetEffectCandidates);
			CollectionAssert.AreEqual(
				mExpectedSetEffects.Select(effect => effect.Key).ToArray(),
				MitamaEffectValueDefinition.SetEffectCandidates.ToArray());
			CollectionAssert.AreEqual(
				mExpectedSetEffects.Select(effect => effect.Key).ToArray(),
				MitamaEffectValueDefinition.GetSetEffectCandidates(SetEffectMode.TwoSet).ToArray());
			Assert.IsFalse(MitamaEffectValueDefinition.SetEffectCandidates.Contains(DisplayText.SPEED));

			foreach (KeyValuePair<string, double> effect in mExpectedSetEffects)
			{
				Assert.AreEqual(effect.Value, MitamaEffectValueResolver.ResolveSetEffect(effect.Key));
				Assert.AreEqual(effect.Value, MitamaEffectValueResolver.ResolveSetEffect(effect.Key, SetEffectMode.TwoSet));
				Assert.AreEqual(
					MitamaEffectValueResolver.ResolveSetEffect(effect.Key),
					MitamaEffectValueResolver.ResolveSetEffect(effect.Key, SetEffectMode.TwoSet));
				Assert.IsTrue(MitamaEffectValueDefinition.TryGetSetEffectValue(
					effect.Key,
					SetEffectMode.TwoSet,
					out double value));
				Assert.AreEqual(effect.Value, value);
				Assert.IsTrue(MitamaEffectValueDefinition.TryGetSetEffectValue(effect.Key, out double legacyValue));
				Assert.AreEqual(effect.Value, legacyValue);
			}
		}

		[TestMethod]
		public void SixSetEffectCandidatesAndValues()
		{
			IReadOnlyList<string> candidates = MitamaEffectValueDefinition.GetSetEffectCandidates(SetEffectMode.SixSet);

			Assert.HasCount(mExpectedSixSetEffects.Length, candidates);
			CollectionAssert.AreEqual(
				mExpectedSixSetEffects.Select(effect => effect.Key).ToArray(),
				candidates.ToArray());
			Assert.IsTrue(candidates.Contains(DisplayText.SPEED));
			Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveSetEffect(DisplayText.NONE, SetEffectMode.SixSet));

			foreach (KeyValuePair<string, double> effect in mExpectedSixSetEffects)
			{
				Assert.AreEqual(effect.Value, MitamaEffectValueResolver.ResolveSetEffect(effect.Key, SetEffectMode.SixSet));
				Assert.IsTrue(MitamaEffectValueDefinition.TryGetSetEffectValue(
					effect.Key,
					SetEffectMode.SixSet,
					out double value));
				Assert.AreEqual(effect.Value, value);
			}
		}

		[TestMethod]
		public void UniqueEffectCandidatesAndValues()
		{
			Assert.HasCount(mExpectedUniqueEffects.Length, MitamaEffectValueDefinition.UniqueEffectCandidates);
			CollectionAssert.AreEqual(
				mExpectedUniqueEffects.Select(effect => effect.Key).ToArray(),
				MitamaEffectValueDefinition.UniqueEffectCandidates.ToArray());

			foreach (KeyValuePair<string, double> effect in mExpectedUniqueEffects)
			{
				Assert.AreEqual(effect.Value, MitamaEffectValueResolver.ResolveUniqueEffect(effect.Key));
			}
		}

		[TestMethod]
		public void UndefinedValuesReturnZeroForBothSetEffectModes()
		{
			string[] undefinedTexts = { null!, string.Empty, "未知の効果" };

			foreach (string text in undefinedTexts)
			{
				Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveSetEffect(text));
				Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveSetEffect(text, SetEffectMode.TwoSet));
				Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveSetEffect(text, SetEffectMode.SixSet));
				Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveUniqueEffect(text));
				Assert.IsFalse(MitamaEffectValueDefinition.TryGetSetEffectValue(
					text,
					SetEffectMode.TwoSet,
					out double twoSetValue));
				Assert.AreEqual(0.0, twoSetValue);
				Assert.IsFalse(MitamaEffectValueDefinition.TryGetSetEffectValue(
					text,
					SetEffectMode.SixSet,
					out double sixSetValue));
				Assert.AreEqual(0.0, sixSetValue);
			}
		}

		[TestMethod]
		public void SetEffectValuesAreUnavailableInTheOtherMode()
		{
			Assert.IsFalse(MitamaEffectValueDefinition.TryGetSetEffectValue(
				DisplayText.SPEED,
				SetEffectMode.TwoSet,
				out double twoSetValue));
			Assert.AreEqual(0.0, twoSetValue);
			Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveSetEffect(DisplayText.SPEED, SetEffectMode.TwoSet));
		}

		[TestMethod]
		public void InvalidSetEffectModeThrows()
		{
			SetEffectMode invalidMode = (SetEffectMode)int.MaxValue;

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(
				() => MitamaEffectValueDefinition.GetSetEffectCandidates(invalidMode));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(
				() => MitamaEffectValueDefinition.TryGetSetEffectValue(DisplayText.NONE, invalidMode, out _));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(
				() => MitamaEffectValueResolver.ResolveSetEffect(DisplayText.NONE, invalidMode));
		}

		[TestMethod]
		public void CriticalDamageIsNotAvailableForUniqueEffect()
		{
			Assert.IsFalse(MitamaEffectValueDefinition.UniqueEffectCandidates.Contains(DisplayText.CRITICAL_DAMAGE));
			Assert.AreEqual(0.0, MitamaEffectValueResolver.ResolveUniqueEffect(DisplayText.CRITICAL_DAMAGE));
		}

		[TestMethod]
		public void OperatorInitializesEffectComboBoxesInDefinitionOrder()
		{
			using (var radioPanel = new Panel())
			using (var mainStatComboBox = new ComboBox())
			using (var mainStatValueTextBox = new TextBox())
			using (var subStatComboBox = new ComboBox())
			using (var subStatValueTextBox = new TextBox())
			{
				RadioButton twoSetRadioButton = new RadioButton { Checked = true };
				RadioButton sixSetRadioButton = new RadioButton();
				radioPanel.Controls.Add(twoSetRadioButton);
				radioPanel.Controls.Add(sixSetRadioButton);

				ComboBox[] setEffectComboBoxes = Enumerable.Range(0, 3).Select(_ => new ComboBox()).ToArray();
				ComboBox[] uniqueEffectComboBoxes = Enumerable.Range(0, 6).Select(_ => new ComboBox()).ToArray();

				try
				{
					var slot = new MitamaSlotInputControl
					{
						MainStatComboBox = mainStatComboBox,
						MainValueTextBox = mainStatValueTextBox,
						SubStats = new[]
						{
							new SubStatInputControl
							{
								TypeComboBox = subStatComboBox,
								ValueTextBox = subStatValueTextBox
							}
						}
					};
					mainStatComboBox.Text = DisplayText.ATTACK;
					mainStatValueTextBox.Text = "123";
					subStatComboBox.Text = DisplayText.SPEED;
					subStatValueTextBox.Text = "8";

					var tracker = new PerformanceTracker();
					var comboBoxOperator = new ComboBoxOperator(tracker);
					var controls = new MitamaInputControlSet(
						new[] { slot },
						setEffectComboBoxes,
						uniqueEffectComboBoxes,
						twoSetRadioButton,
						sixSetRadioButton);
					var inputOperator = new MitamaInputOperator(controls, comboBoxOperator, tracker);
					var changedSources = new List<string>();
					var inputFunction = new MitamaInputFunction(inputOperator, tracker, changedSources.Add, () => false);

					inputOperator.InitializeSetEffectComboBoxes();
					inputOperator.InitializeUniqueEffectComboBoxes();
					inputFunction.RegisterInputChangedEvents();

					CollectionAssert.AreEqual(
						mExpectedSetEffects.Select(effect => effect.Key).ToArray(),
						setEffectComboBoxes[0].Items.Cast<string>().ToArray());
					CollectionAssert.AreEqual(
						mExpectedUniqueEffects.Select(effect => effect.Key).ToArray(),
						uniqueEffectComboBoxes[0].Items.Cast<string>().ToArray());
					Assert.AreEqual(SetEffectMode.TwoSet, inputOperator.GetSetEffectMode());
					Assert.IsTrue(twoSetRadioButton.Checked);
					Assert.IsFalse(sixSetRadioButton.Checked);
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.Enabled));

					var initialMeasurements = tracker.GetSnapshot();
					Assert.AreEqual(3, initialMeasurements.Single(item => item.Target == "SetEffect.AddRange").Count);
					Assert.AreEqual(6, initialMeasurements.Single(item => item.Target == "UniqueEffect.AddRange").Count);

					setEffectComboBoxes[0].SelectedItem = DisplayText.CRITICAL_RATE;
					setEffectComboBoxes[1].SelectedItem = DisplayText.CRITICAL_DAMAGE;
					uniqueEffectComboBoxes[0].SelectedItem = DisplayText.CRITICAL_RATE;
					MitamaSetInputModel twoSetInput = inputOperator.CreateInputModel();
					Assert.AreEqual(SetEffectMode.TwoSet, twoSetInput.SetEffectMode);
					Assert.HasCount(3, twoSetInput.SetEffects);
					Assert.HasCount(6, twoSetInput.UniqueEffects);
					Assert.AreEqual("15", twoSetInput.SetEffects[0].Stat.ValueText);
					Assert.AreEqual("20", twoSetInput.SetEffects[1].Stat.ValueText);
					changedSources.Clear();

					sixSetRadioButton.Checked = true;

					Assert.HasCount(1, changedSources);
					Assert.AreEqual("Input.SetEffectMode", changedSources[0]);
					Assert.AreEqual(SetEffectMode.SixSet, inputOperator.GetSetEffectMode());
					Assert.IsFalse(twoSetRadioButton.Checked);
					Assert.IsTrue(sixSetRadioButton.Checked);
					CollectionAssert.AreEqual(
						mExpectedSixSetEffects.Select(effect => effect.Key).ToArray(),
						setEffectComboBoxes[0].Items.Cast<string>().ToArray());
					Assert.IsTrue(setEffectComboBoxes[0].Enabled);
					Assert.IsFalse(setEffectComboBoxes[1].Enabled);
					Assert.IsFalse(setEffectComboBoxes[2].Enabled);
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => !comboBox.Enabled));
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));

					setEffectComboBoxes[0].SelectedItem = DisplayText.CRITICAL_RATE;
					setEffectComboBoxes[1].SelectedItem = DisplayText.CRITICAL_RATE;
					uniqueEffectComboBoxes[0].SelectedItem = DisplayText.CRITICAL_RATE;

					MitamaSetInputModel sixSetInput = inputOperator.CreateInputModel();

					Assert.AreEqual(SetEffectMode.SixSet, sixSetInput.SetEffectMode);
					Assert.HasCount(1, sixSetInput.Mitamas);
					Assert.HasCount(3, sixSetInput.SetEffects);
					Assert.HasCount(6, sixSetInput.UniqueEffects);
					Assert.AreEqual("75", sixSetInput.SetEffects[0].Stat.ValueText);
					Assert.AreEqual("", sixSetInput.SetEffects[1].Stat.Type);
					Assert.AreEqual("0", sixSetInput.SetEffects[1].Stat.ValueText);
					Assert.AreEqual("", sixSetInput.UniqueEffects[0].Stat.Type);
					Assert.AreEqual("0", sixSetInput.UniqueEffects[0].Stat.ValueText);
					Assert.AreEqual(DisplayText.ATTACK, sixSetInput.Mitamas[0].MainStat.Type);
					Assert.AreEqual("123", sixSetInput.Mitamas[0].MainStat.ValueText);
					Assert.AreEqual(DisplayText.SPEED, sixSetInput.Mitamas[0].SubStat[0].Type);
					Assert.AreEqual("8", sixSetInput.Mitamas[0].SubStat[0].ValueText);

					setEffectComboBoxes[0].SelectedItem = DisplayText.SPEED;
					Assert.AreEqual("50", inputOperator.CreateInputModel().SetEffects[0].Stat.ValueText);
					changedSources.Clear();

					inputFunction.SetSetEffectMode(SetEffectMode.TwoSet);

					Assert.HasCount(1, changedSources);
					Assert.AreEqual("Input.SetEffectMode", changedSources[0]);
					Assert.AreEqual(SetEffectMode.TwoSet, inputOperator.GetSetEffectMode());
					Assert.IsTrue(twoSetRadioButton.Checked);
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));
					Assert.AreEqual(9, tracker.GetSnapshot().Single(item => item.Target == "SetEffect.AddRange").Count);

					inputFunction.SetSetEffectMode(SetEffectMode.TwoSet);
					Assert.HasCount(1, changedSources);
					Assert.AreEqual(9, tracker.GetSnapshot().Single(item => item.Target == "SetEffect.AddRange").Count);

					inputFunction.SetSetEffectMode(SetEffectMode.SixSet);
					setEffectComboBoxes[0].SelectedItem = DisplayText.SPEED;
					inputFunction.Clear();

					Assert.AreEqual(SetEffectMode.TwoSet, inputOperator.GetSetEffectMode());
					Assert.IsTrue(twoSetRadioButton.Checked);
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(setEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));
					Assert.IsTrue(uniqueEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));
					Assert.AreEqual("", inputOperator.CreateInputModel().Mitamas[0].MainStat.Type);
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
		}
	}
}
