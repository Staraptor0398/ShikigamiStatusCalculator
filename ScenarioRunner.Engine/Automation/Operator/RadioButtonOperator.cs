using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using System;

namespace ScenarioRunner.Automation.Operator
{
	public class RadioButtonOperator
	{
		public void Select(AutomationElement parent, string automationId)
		{
			RadioButton radioButton = getRadioButton(parent, automationId);

			select(radioButton);
		}

		public void Select(AutomationElement element)
		{
			RadioButton radioButton = getRadioButton(element);

			select(radioButton);
		}

		public bool IsChecked(AutomationElement parent, string automationId)
		{
			RadioButton radioButton = getRadioButton(parent, automationId);

			return isChecked(radioButton);
		}

		public bool IsChecked(AutomationElement element)
		{
			RadioButton radioButton = getRadioButton(element);

			return isChecked(radioButton);
		}

		private void select(RadioButton radioButton)
		{
			if (!radioButton.Properties.IsEnabled.ValueOrDefault)
			{
				throw new InvalidOperationException("RadioButton is disabled.");
			}

			if (!radioButton.Patterns.SelectionItem.IsSupported)
			{
				throw new InvalidOperationException("SelectionItemPattern is not supported by RadioButton.");
			}

			if (!radioButton.IsChecked)
			{
				radioButton.IsChecked = true;
			}
		}

		private bool isChecked(RadioButton radioButton)
		{
			if (!radioButton.Patterns.SelectionItem.IsSupported)
			{
				throw new InvalidOperationException("SelectionItemPattern is not supported by RadioButton.");
			}

			return radioButton.IsChecked;
		}

		private RadioButton getRadioButton(AutomationElement parent, string automationId)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			var radioButtonElement = parent.FindFirstDescendant(cf => cf.ByAutomationId(automationId).And(cf.ByControlType(ControlType.RadioButton)));

			if (radioButtonElement == null)
			{
				throw new InvalidOperationException($"RadioButton was not found: {automationId}");
			}

			return getRadioButton(radioButtonElement);
		}

		private RadioButton getRadioButton(AutomationElement element)
		{
			if (element == null)
			{
				throw new ArgumentNullException(nameof(element));
			}

			if (element.Properties.ControlType.ValueOrDefault != ControlType.RadioButton)
			{
				throw new InvalidOperationException("Element is not a RadioButton.");
			}

			return element.AsRadioButton();
		}
	}
}
