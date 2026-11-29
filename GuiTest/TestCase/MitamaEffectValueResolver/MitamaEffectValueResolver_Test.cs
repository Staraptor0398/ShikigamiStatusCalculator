using Gui.ControlSet;
using Gui.Definition;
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
			using (var setEffectComboBox = new ComboBox())
			using (var uniqueEffectComboBox = new ComboBox())
			{
				var tracker = new PerformanceTracker();
				var comboBoxOperator = new ComboBoxOperator(tracker);
				var controls = new MitamaInputControlSet(
					Array.Empty<MitamaSlotInputControl>(),
					new[] { setEffectComboBox },
					new[] { uniqueEffectComboBox });
				var inputOperator = new MitamaInputOperator(controls, comboBoxOperator, tracker);

				inputOperator.InitializeSetEffectComboBoxes();
				inputOperator.InitializeUniqueEffectComboBoxes();

				CollectionAssert.AreEqual(
					mExpectedSetEffects.Select(effect => effect.Key).ToArray(),
					setEffectComboBox.Items.Cast<string>().ToArray());
				CollectionAssert.AreEqual(
					mExpectedUniqueEffects.Select(effect => effect.Key).ToArray(),
					uniqueEffectComboBox.Items.Cast<string>().ToArray());
				Assert.AreEqual(-1, setEffectComboBox.SelectedIndex);
				Assert.AreEqual(string.Empty, setEffectComboBox.Text);
				Assert.AreEqual(-1, uniqueEffectComboBox.SelectedIndex);
				Assert.AreEqual(string.Empty, uniqueEffectComboBox.Text);

				Assert.AreEqual(1, tracker.GetSnapshot().Single(item => item.Target == "SetEffect.AddRange").Count);
				Assert.AreEqual(1, tracker.GetSnapshot().Single(item => item.Target == "UniqueEffect.AddRange").Count);
			}
		}
	}
}
