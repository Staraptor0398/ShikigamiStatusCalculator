using Gui.Form.Control;
using Gui.Model;
using Gui.Resolver;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Gui.Factory
{
	public static class MitamaSetInputModelFactory
	{
		public static MitamaSetInputModel Create(
			MitamaSlotInputControl[] slots,
			ComboBox[] setEffectComboBoxes,
			ComboBox[] uniqueEffectComboBoxes)
		{
			return Create(slots, setEffectComboBoxes, uniqueEffectComboBoxes, SetEffectMode.TwoSet);
		}

		public static MitamaSetInputModel Create(
			MitamaSlotInputControl[] slots,
			ComboBox[] setEffectComboBoxes,
			ComboBox[] uniqueEffectComboBoxes,
			SetEffectMode mode)
		{
			if (mode != SetEffectMode.TwoSet && mode != SetEffectMode.SixSet)
			{
				throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported SetEffectMode.");
			}

			return new MitamaSetInputModel
			{
				SetEffectMode = mode,
				Mitamas = createMitamas(slots),
				SetEffects = createSetEffects(setEffectComboBoxes, mode),
				UniqueEffects = createUniqueEffects(uniqueEffectComboBoxes, mode)
			};
		}

		private static List<MitamaInputModel> createMitamas(MitamaSlotInputControl[] slots)
		{
			var list = new List<MitamaInputModel>();

			foreach (MitamaSlotInputControl slot in slots)
			{
				list.Add(createMitama(slot));
			}

			return list;
		}

		private static MitamaInputModel createMitama(MitamaSlotInputControl slot)
		{
			if (slot == null)
			{
				return null;
			}

			return new MitamaInputModel
			{
				MainStat = createStatValue(slot.MainStatComboBox, slot.MainValueTextBox),
				SubStat = createSubStats(slot.SubStats)
			};
		}

		private static List<StatValueInputModel> createSubStats(SubStatInputControl[] subStats)
		{
			if (subStats == null)
			{
				return null;
			}

			var list = new List<StatValueInputModel>();

			foreach (SubStatInputControl subStat in subStats)
			{
				list.Add(createStatValue(subStat.TypeComboBox, subStat.ValueTextBox));
			}

			return list;
		}

		private static StatValueInputModel createStatValue(ComboBox cmbType, TextBox txtValue)
		{
			if (cmbType == null || txtValue == null)
			{
				return null;
			}

			return new StatValueInputModel
			{
				Type = cmbType.Text,
				ValueText = txtValue.Text
			};
		}

		private static List<SetEffectInputModel> createSetEffects(ComboBox[] comboBoxes, SetEffectMode mode)
		{
			var list = new List<SetEffectInputModel>();

			for (int i = 0; i < comboBoxes.Length; i++)
			{
				list.Add(mode == SetEffectMode.SixSet && i > 0
					? createEmptyEffect()
					: createSetEffect(comboBoxes[i], mode));
			}

			return list;
		}

		private static SetEffectInputModel createSetEffect(ComboBox comboBox, SetEffectMode mode)
		{
			if (comboBox == null)
			{
				return null;
			}

			return new SetEffectInputModel
			{
				Stat = new StatValueInputModel
				{
					Type = comboBox.Text,
					ValueText = MitamaEffectValueResolver.ResolveSetEffect(comboBox.Text, mode).ToString()
				}
			};
		}

		private static List<SetEffectInputModel> createUniqueEffects(ComboBox[] comboBoxes, SetEffectMode mode)
		{
			var list = new List<SetEffectInputModel>();

			foreach (ComboBox comboBox in comboBoxes)
			{
				list.Add(mode == SetEffectMode.SixSet
					? createEmptyEffect()
					: createUniqueEffect(comboBox));
			}

			return list;
		}

		private static SetEffectInputModel createEmptyEffect()
		{
			return new SetEffectInputModel
			{
				Stat = new StatValueInputModel
				{
					Type = "",
					ValueText = "0"
				}
			};
		}

		private static SetEffectInputModel createUniqueEffect(ComboBox comboBox)
		{
			if (comboBox == null)
			{
				return null;
			}

			return new SetEffectInputModel
			{
				Stat = new StatValueInputModel
				{
					Type = comboBox.Text,
					ValueText = MitamaEffectValueResolver.ResolveUniqueEffect(comboBox.Text).ToString()
				}
			};
		}
	}
}
