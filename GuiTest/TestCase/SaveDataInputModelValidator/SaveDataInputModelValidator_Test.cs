using Gui.Form.Control;
using Gui.Model;
using Gui.Validation;
using System.Windows.Forms;

namespace GuiTest.TestCase
{
	[TestClass]
	public class SaveDataInputModelValidator_Test
	{
		[TestMethod]
		public void SixSetModeIsRejectedByCurrentUiValidation()
		{
			MitamaSetInputModel inputModel = new MitamaSetInputModel
			{
				SetEffectMode = SetEffectMode.SixSet
			};

			bool exceptionThrown = false;

			try
			{
				SaveDataInputModelValidator.Validate(
					inputModel,
					new MitamaSlotInputControl[0],
					new ComboBox[0],
					new ComboBox[0]);
			}
			catch (InvalidOperationException)
			{
				exceptionThrown = true;
			}

			Assert.IsTrue(exceptionThrown);
		}
	}
}
