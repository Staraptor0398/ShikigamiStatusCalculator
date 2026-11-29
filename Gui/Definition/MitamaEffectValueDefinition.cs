using System.Collections.Generic;
using System.Collections.ObjectModel;
using Gui.Model;

namespace Gui.Definition
{
	internal static class MitamaEffectValueDefinition
	{
		private static readonly EffectValueMap mTwoSetEffect = new EffectValueMap(new KeyValuePair<string, double>[]
		{
			new KeyValuePair<string, double>(DisplayText.NONE, 0.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_DAMAGE, 20.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_HIT, 15.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_RESIST, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_ATTACK_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_HP_RATE, 15.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_DEFENSE_RATE, 30.0)
		});

		private static readonly EffectValueMap mSixSetEffect = new EffectValueMap(new KeyValuePair<string, double>[]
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
		});

		private static readonly EffectValueMap mUniqueEffect = new EffectValueMap(new KeyValuePair<string, double>[]
		{
			new KeyValuePair<string, double>(DisplayText.NONE, 0.0),
			new KeyValuePair<string, double>(DisplayText.CRITICAL_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_HIT, 8.0),
			new KeyValuePair<string, double>(DisplayText.EFFECT_RESIST, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_ATTACK_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_HP_RATE, 8.0),
			new KeyValuePair<string, double>(DisplayText.ADDITIONAL_DEFENSE_RATE, 16.0)
		});

		internal static IReadOnlyList<string> SetEffectCandidates => GetSetEffectCandidates(SetEffectMode.TwoSet);

		internal static IReadOnlyList<string> UniqueEffectCandidates => mUniqueEffect.Candidates;

		internal static IReadOnlyList<string> GetSetEffectCandidates(SetEffectMode mode)
		{
			return getSetEffectMap(mode).Candidates;
		}

		internal static bool TryGetSetEffectValue(string text, out double value)
		{
			return TryGetSetEffectValue(text, SetEffectMode.TwoSet, out value);
		}

		internal static bool TryGetSetEffectValue(string text, SetEffectMode mode, out double value)
		{
			return getSetEffectMap(mode).TryGetValue(text, out value);
		}

		internal static bool TryGetUniqueEffectValue(string text, out double value)
		{
			return mUniqueEffect.TryGetValue(text, out value);
		}

		private static EffectValueMap getSetEffectMap(SetEffectMode mode)
		{
			switch (mode)
			{
				case SetEffectMode.TwoSet: return mTwoSetEffect;
				case SetEffectMode.SixSet: return mSixSetEffect;
				default: throw new System.ArgumentOutOfRangeException(nameof(mode), mode, null);
			}
		}

		private sealed class EffectValueMap
		{
			private readonly IReadOnlyDictionary<string, double> mValues;

			public IReadOnlyList<string> Candidates { get; }

			public EffectValueMap(IEnumerable<KeyValuePair<string, double>> definitions)
			{
				var candidates = new List<string>();
				var values = new Dictionary<string, double>();

				foreach (KeyValuePair<string, double> definition in definitions)
				{
					candidates.Add(definition.Key);
					values.Add(definition.Key, definition.Value);
				}

				Candidates = candidates.AsReadOnly();
				mValues = new ReadOnlyDictionary<string, double>(values);
			}

			public bool TryGetValue(string text, out double value)
			{
				if (text == null)
				{
					value = 0.0;
					return false;
				}

				return mValues.TryGetValue(text, out value);
			}
		}
	}
}
