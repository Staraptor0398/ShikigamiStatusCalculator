using Gui.Form.Control;
using System;
using System.Windows.Forms;

namespace Gui.ControlSet
{
	internal sealed class MitamaInputControlSet
	{
		public MitamaSlotInputControl[] Slots { get; }
		public ComboBox[] SetEffects { get; }
		public ComboBox[] UniqueEffects { get; }
		public RadioButton TwoSetEffectRadioButton { get; }
		public RadioButton SixSetEffectRadioButton { get; }

		public MitamaInputControlSet(
			MitamaSlotInputControl[] slots,
			ComboBox[] setEffects,
			ComboBox[] uniqueEffects,
			RadioButton twoSetEffectRadioButton,
			RadioButton sixSetEffectRadioButton)
		{
			if (slots == null)
			{
				throw new ArgumentNullException(nameof(slots));
			}
			if (setEffects == null)
			{
				throw new ArgumentNullException(nameof(setEffects));
			}
			if (uniqueEffects == null)
			{
				throw new ArgumentNullException(nameof(uniqueEffects));
			}
			if (twoSetEffectRadioButton == null)
			{
				throw new ArgumentNullException(nameof(twoSetEffectRadioButton));
			}
			if (sixSetEffectRadioButton == null)
			{
				throw new ArgumentNullException(nameof(sixSetEffectRadioButton));
			}

			Slots = slots;
			SetEffects = setEffects;
			UniqueEffects = uniqueEffects;
			TwoSetEffectRadioButton = twoSetEffectRadioButton;
			SixSetEffectRadioButton = sixSetEffectRadioButton;
		}
	}
}
