using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using ScenarioRunner.Automation.Definition;
using System;
using System.Collections.Generic;

namespace ScenarioRunner.Automation.Operator.Feature
{
	public class InputOperator
	{
		private readonly ButtonOperator mButtonOperator;
		private readonly ComboBoxOperator mComboBoxOperator;
		private readonly DialogOperator mDialogOperator;
		private readonly GuiOperator mGuiOperator;
		private readonly RadioButtonOperator mRadioButtonOperator;
		private readonly TextBoxOperator mTextBoxOperator;


		public InputOperator()
		{
			mButtonOperator = new ButtonOperator();
			mComboBoxOperator = new ComboBoxOperator();
			mDialogOperator = new DialogOperator();
			mGuiOperator = new GuiOperator();
			mRadioButtonOperator = new RadioButtonOperator();
			mTextBoxOperator = new TextBoxOperator();
		}

		public void Equip(GuiSession session, IReadOnlyList<string> arguments)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}
			if (arguments == null)
			{
				throw new ArgumentNullException(nameof(arguments));
			}

			AutomationElementMap elementMap = getElementMap(session);

			switch (arguments[0])
			{
				case "MAIN":
					equipMain(elementMap, arguments);
					break;
				case "SUB":
					equipSub(elementMap, arguments);
					break;
				case "SET":
					equipSet(elementMap, arguments);
					break;
				case "UNIQUE":
					equipUnique(elementMap, arguments);
					break;
				default:
					throw new InvalidOperationException($"Unknown EQUIP MITAMA target: {arguments[0]}");
			}
		}

		public void SelectSetEffectMode(GuiSession session, string mode)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			string automationId;
			switch (mode)
			{
				case "2":
					automationId = AutomationIds.MainForm.TWO_SET_EFFECT_MODE;
					break;
				case "6":
					automationId = AutomationIds.MainForm.SIX_SET_EFFECT_MODE;
					break;
				default:
					throw new InvalidOperationException($"Unknown set effect mode: {mode}");
			}

			AutomationElementMap elementMap = getElementMap(session);
			AutomationElement element = elementMap.Get(automationId, ControlType.RadioButton);

			mRadioButtonOperator.Select(element);
		}

		public void CheckSetEffectMode(GuiSession session, string expectedMode)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			AutomationElementMap elementMap = getElementMap(session);
			string actualMode = GetSetEffectMode(elementMap);

			if (!string.Equals(expectedMode, actualMode, StringComparison.Ordinal))
			{
				throw new InvalidOperationException($"Set effect mode mismatch: Expected={expectedMode}, Actual={actualMode}");
			}
		}

		internal string GetSetEffectMode(AutomationElementMap elementMap)
		{
			if (elementMap == null)
			{
				throw new ArgumentNullException(nameof(elementMap));
			}

			AutomationElement twoSetElement = elementMap.Get(
				AutomationIds.MainForm.TWO_SET_EFFECT_MODE,
				ControlType.RadioButton);
			AutomationElement sixSetElement = elementMap.Get(
				AutomationIds.MainForm.SIX_SET_EFFECT_MODE,
				ControlType.RadioButton);

			bool isTwoSetChecked = mRadioButtonOperator.IsChecked(twoSetElement);
			bool isSixSetChecked = mRadioButtonOperator.IsChecked(sixSetElement);

			if (isTwoSetChecked == isSixSetChecked)
			{
				throw new InvalidOperationException("Set effect mode could not be determined uniquely.");
			}

			return isTwoSetChecked ? "2" : "6";
		}

		public void OpenClearDialog(GuiSession session)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			AutomationElement clearButton = mGuiOperator.GetMainElement(session, AutomationIds.MainForm.CLEAR, ControlType.Button);
			mButtonOperator.PostClick(clearButton);
		}

		public void Clear(GuiSession session)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			string stage = "OpenClearDialog";

			try
			{
				OpenClearDialog(session);

				stage = "ConfirmClear";

				Window dialog = mDialogOperator.GetActiveDialog(session);

				if (dialog == null)
				{
					throw new InvalidOperationException("Clear confirmation dialog was not found.");
				}

				mButtonOperator.Click(dialog, AutomationIds.MessageBox.YES);

				// 確認ダイアログは閉じられるため、後続の操作で古いUI要素を参照しないようキャッシュを破棄する。
				session.LastCheckedDialog = null;
				session.LastCheckedDialogButtons = null;

				stage = "WaitForClearCompleted";

				if (!session.Application.WaitWhileBusy(TimeSpan.FromSeconds(5)))
				{
					throw new InvalidOperationException("Clear operation did not complete within 5 seconds.");
				}
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException($"InputOperator.Clear failed at stage '{stage}': " + $"{ex.Message}", ex);
			}
		}

		public void CheckCleared(GuiSession session)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			AutomationElementMap elementMap = getElementMap(session);

			string mode = GetSetEffectMode(elementMap);
			if (!string.Equals(mode, "2", StringComparison.Ordinal))
			{
				throw new InvalidOperationException($"Set effect mode was not cleared: Expected=2, Actual={mode}");
			}

			checkComboBoxCleared(elementMap, AutomationIds.MainForm.SHIKIGAMI);
			checkTextBoxCleared(elementMap, AutomationIds.MainForm.BASE_STATS);

			for (int mitamaSlot = 1; mitamaSlot <= 6; mitamaSlot++)
			{
				checkComboBoxCleared(elementMap, AutomationIds.MainForm.MainStat(mitamaSlot));
				checkTextBoxCleared(elementMap, AutomationIds.MainForm.MainStatValue(mitamaSlot));

				for (int subSlot = 1; subSlot <= 4; subSlot++)
				{
					checkComboBoxCleared(elementMap, AutomationIds.MainForm.SubStat(mitamaSlot, subSlot));
					checkTextBoxCleared(elementMap, AutomationIds.MainForm.SubStatValue(mitamaSlot, subSlot));
				}
			}

			for (int slot = 1; slot <= 3; slot++)
			{
				checkComboBoxCleared(elementMap, AutomationIds.MainForm.SetEffect(slot));
			}

			for (int slot = 1; slot <= 6; slot++)
			{
				checkComboBoxCleared(elementMap, AutomationIds.MainForm.UniqueEffect(slot));
			}

			checkTextBoxCleared(elementMap, AutomationIds.MainForm.MITAMA_ONLY);
			checkTextBoxCleared(elementMap, AutomationIds.MainForm.FINAL_STATS);
		}

		private void equipMain(AutomationElementMap elementMap, IReadOnlyList<string> arguments)
		{
			int mitamaSlot = int.Parse(arguments[1]);
			string statType = arguments[2];

			AutomationElement element = elementMap.Get(AutomationIds.MainForm.MainStat(mitamaSlot), ControlType.ComboBox);

			mComboBoxOperator.SelectItem(element, statType);
		}

		private void equipSub(AutomationElementMap elementMap, IReadOnlyList<string> arguments)
		{
			int mitamaSlot = int.Parse(arguments[1]);
			int subSlot = int.Parse(arguments[2]);

			if (arguments.Count >= 4 && !string.IsNullOrEmpty(arguments[3]))
			{
				AutomationElement comboBoxElement = elementMap.Get(AutomationIds.MainForm.SubStat(mitamaSlot, subSlot), ControlType.ComboBox);

				mComboBoxOperator.SelectItem(comboBoxElement, arguments[3]);
			}

			if (arguments.Count >= 5)
			{
				AutomationElement textBoxElement = elementMap.Get(AutomationIds.MainForm.SubStatValue(mitamaSlot, subSlot));

				mTextBoxOperator.SetText(textBoxElement, arguments[4]);
			}
		}

		private void equipSet(AutomationElementMap elementMap, IReadOnlyList<string> arguments)
		{
			int slot = int.Parse(arguments[1]);
			string statType = arguments[2];

			AutomationElement element = elementMap.Get(AutomationIds.MainForm.SetEffect(slot), ControlType.ComboBox);

			mComboBoxOperator.SelectItem(element, statType);
		}

		private void equipUnique(AutomationElementMap elementMap, IReadOnlyList<string> arguments)
		{
			int slot = int.Parse(arguments[1]);
			string statType = arguments[2];

			AutomationElement element = elementMap.Get(AutomationIds.MainForm.UniqueEffect(slot), ControlType.ComboBox);

			mComboBoxOperator.SelectItem(element, statType);
		}

		private void checkComboBoxCleared(AutomationElementMap elementMap, string automationId)
		{
			AutomationElement element = elementMap.Get(automationId, ControlType.ComboBox);
			string value = mComboBoxOperator.GetValue(element);

			if (!string.IsNullOrWhiteSpace(value))
			{
				throw new InvalidOperationException($"ComboBox was not cleared: {automationId}, value={value}");
			}
		}

		private void checkTextBoxCleared(AutomationElementMap elementMap, string automationId)
		{
			AutomationElement element = elementMap.Get(automationId);
			string text = mTextBoxOperator.GetText(element);

			if (!string.IsNullOrWhiteSpace(text))
			{
				throw new InvalidOperationException($"TextBox was not cleared: {automationId}, value={text}");
			}
		}

		private AutomationElementMap getElementMap(GuiSession session)
		{
			return mGuiOperator.GetMainElementMap(session);
		}
	}
}
