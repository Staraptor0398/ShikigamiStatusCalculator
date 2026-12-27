using Gui.ControlSet;
using Gui.Converter;
using Gui.Definition;
using Gui.Dialog;
using Gui.Form.Control;
using Gui.Function;
using Gui.Logging;
using Gui.Model;
using Gui.Operator;
using GuiTest.TestData;
using GuiTest.TestUtil;
using System.Windows.Forms;

namespace GuiTest.TestCase
{
	[TestClass]
	[DoNotParallelize]
	public class SaveDataApplyFunction_Test
	{
		[TestMethod]
		public void ApplyBuildSuccess()
		{
			StaTestRunner.Run(() =>
			{
				using (var fixture = new ApplyFixture(null))
				{
					MitamaSetInputModel target = loadValidInputModel();

					fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "After", target);

					Assert.AreEqual("After", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);

					assertInputEqual(target, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		[TestMethod]
		public void ApplyMitamaSetSwitchesModesAndPreservesTheSelectedState()
		{
			StaTestRunner.Run(() =>
			{
				using (var fixture = new ApplyFixture(checkpoint => { }))
				{
					MitamaSetInputModel initialTwoSetInput = loadValidInputModel();
					fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", initialTwoSetInput);
					assertInputEqual(initialTwoSetInput, fixture.MitamaOperator.CreateInputModel());

					MitamaSetInputModel sixSetInput = createSixSetInputModel();

					fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", sixSetInput);

					Assert.AreEqual(SetEffectMode.SixSet, fixture.MitamaOperator.GetSetEffectMode());
					Assert.IsFalse(fixture.TwoSetEffectRadioButton.Checked);
					Assert.IsTrue(fixture.SixSetEffectRadioButton.Checked);
					Assert.AreEqual("50", fixture.MitamaOperator.CreateInputModel().SetEffects[0].Stat.ValueText);
					Assert.IsTrue(fixture.SetEffectComboBoxes[0].Enabled);
					Assert.IsFalse(fixture.SetEffectComboBoxes[1].Enabled);
					Assert.IsFalse(fixture.UniqueEffectComboBoxes[0].Enabled);
					Assert.Contains(DisplayText.SPEED, fixture.SetEffectComboBoxes[0].Items);

					MitamaSetInputModel appliedSixSet = fixture.MitamaOperator.CreateInputModel();
					assertInputEqual(sixSetInput, appliedSixSet);
					fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", sixSetInput);
					assertInputEqual(sixSetInput, fixture.MitamaOperator.CreateInputModel());

					MitamaSetInputModel sixSetWithNone = createSixSetInputModel();
					sixSetWithNone.SetEffects[1].Stat.Type = DisplayText.NONE;
					sixSetWithNone.SetEffects[2].Stat.Type = DisplayText.NONE;
					foreach (SetEffectInputModel uniqueEffect in sixSetWithNone.UniqueEffects)
					{
						uniqueEffect.Stat.Type = DisplayText.NONE;
					}

					fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", sixSetWithNone);

					Assert.AreEqual(-1, fixture.SetEffectComboBoxes[1].SelectedIndex);
					Assert.AreEqual(-1, fixture.SetEffectComboBoxes[2].SelectedIndex);
					Assert.IsTrue(fixture.UniqueEffectComboBoxes.All(comboBox => comboBox.SelectedIndex == -1));

					MitamaSetInputModel twoSetInput = loadValidInputModel();
					fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", twoSetInput);

					Assert.AreEqual(SetEffectMode.TwoSet, fixture.MitamaOperator.GetSetEffectMode());
					Assert.IsTrue(fixture.TwoSetEffectRadioButton.Checked);
					Assert.IsTrue(fixture.SetEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(fixture.UniqueEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.DoesNotContain(DisplayText.SPEED, fixture.SetEffectComboBoxes[0].Items);
					Assert.AreEqual("15", fixture.MitamaOperator.CreateInputModel().SetEffects[0].Stat.ValueText);
					assertInputEqual(twoSetInput, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		[TestMethod]
		public void ApplyFailureRollbackSuccess()
		{
			StaTestRunner.Run(() =>
			{
				ApplyFixture? fixture = null;
				MitamaSetInputModel? appliedInput = null;
				string? appliedShikigamiName = null;
				bool afterApplyReached = false;
				bool rollbackReached = false;

				fixture = new ApplyFixture(checkpoint =>
				{
					if (checkpoint == SaveDataApplyCheckpoint.AfterApply)
					{
						afterApplyReached = true;

						ApplyFixture currentFixture = fixture ?? throw new InvalidOperationException("Apply fixture is not initialized.");

						appliedShikigamiName = currentFixture.ShikigamiOperator.GetSelectedShikigami()?.Name;
						appliedInput = currentFixture.MitamaOperator.CreateInputModel();

						currentFixture.ShikigamiOperator.SetSelectedRarity(DisplayText.RARITY_ALL);

						Assert.AreEqual(DisplayText.RARITY_ALL, currentFixture.ShikigamiOperator.GetSelectedRarity());

						throw new InvalidOperationException("Injected apply failure.");
					}

					if (checkpoint == SaveDataApplyCheckpoint.BeforeRollbackRestore)
					{
						rollbackReached = true;
					}
				});

				using (fixture)
				{
					// 適用前の御魂データAを実際のコントロールへ設定
					MitamaSetInputModel originalInput = loadValidInputModel();

					fixture.MitamaOperator.ApplyInputModel(originalInput);

					MitamaSetInputModel previousInput = fixture.MitamaOperator.CreateInputModel();

					assertInputEqual(originalInput, previousInput);

					Assert.AreEqual("Before", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);

					fixture.ShikigamiOperator.SetSelectedRarity(DisplayText.RARITY_SSR);

					Assert.AreEqual(DisplayText.RARITY_SSR, fixture.ShikigamiOperator.GetSelectedRarity());

					// 御魂データAとは異なるデータBを作成
					MitamaSetInputModel target = loadValidInputModel();
					target.SetEffectMode = SetEffectMode.SixSet;
					target.SetEffects[1].Stat.Type = "";
					target.SetEffects[1].Stat.ValueText = "0";
					target.SetEffects[2].Stat.Type = "";
					target.SetEffects[2].Stat.ValueText = "0";
					foreach (SetEffectInputModel uniqueEffect in target.UniqueEffects)
					{
						uniqueEffect.Stat.Type = "";
						uniqueEffect.Stat.ValueText = "0";
					}

					target.Mitamas[0].MainStat.ValueText = "555";

					target.Mitamas[0].SubStat[0].Type = DisplayText.SPEED;
					target.Mitamas[0].SubStat[0].ValueText = "9";

					target.Mitamas[1].MainStat.Type = DisplayText.ADDITIONAL_ATTACK_RATE;
					target.Mitamas[1].MainStat.ValueText = "55";

					target.SetEffects[0].Stat.Type = DisplayText.EFFECT_RESIST;
					target.SetEffects[0].Stat.ValueText = "90";

					// AとBが異なることを確認
					Assert.AreNotEqual(previousInput.Mitamas[0].MainStat.ValueText, target.Mitamas[0].MainStat.ValueText);

					Assert.AreNotEqual(previousInput.SetEffects[0].Stat.Type, target.SetEffects[0].Stat.Type);

					try
					{
						fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "After", target);

						Assert.Fail("Apply failure was not detected.");
					}
					catch (InvalidOperationException ex)
					{
						Assert.AreEqual("Injected apply failure.", ex.Message);
					}

					Assert.IsTrue(afterApplyReached);
					Assert.IsTrue(rollbackReached);

					// 例外発生時点ではデータBが適用されていたことを確認
					Assert.AreEqual("After", appliedShikigamiName);

					if (appliedInput == null)
					{
						throw new InvalidOperationException("Input was not captured during the apply checkpoint.");
					}

					assertInputEqual(target, appliedInput);

					// ロールバック後はデータAに完全復元されていることを確認
					Assert.AreEqual("Before", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);
					Assert.AreEqual(DisplayText.RARITY_SSR, fixture.ShikigamiOperator.GetSelectedRarity());
					Assert.IsTrue(fixture.TwoSetEffectRadioButton.Checked);
					Assert.IsTrue(fixture.SetEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.IsTrue(fixture.UniqueEffectComboBoxes.All(comboBox => comboBox.Enabled));
					Assert.DoesNotContain(DisplayText.SPEED, fixture.SetEffectComboBoxes[0].Items);

					assertInputEqual(previousInput, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		[TestMethod]
		public void ApplyBuildSixSetMode()
		{
			StaTestRunner.Run(() =>
			{
				using (var fixture = new ApplyFixture(checkpoint => { }))
				{
					MitamaSetInputModel target = createSixSetInputModel();

					fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "After", target);

					Assert.AreEqual("After", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);
					Assert.AreEqual(SetEffectMode.SixSet, fixture.MitamaOperator.GetSetEffectMode());
					Assert.HasCount(6, fixture.MitamaOperator.CreateInputModel().Mitamas);
					assertInputEqual(target, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		[TestMethod]
		public void ApplyBuildFromSixSetModeToBothModes()
		{
			StaTestRunner.Run(() =>
			{
				using (var fixture = new ApplyFixture(checkpoint => { }))
				{
					fixture.MitamaOperator.ApplyInputModel(createSixSetInputModel());

					MitamaSetInputModel sixSetInput = createSixSetInputModel();
					fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "After", sixSetInput);
					assertInputEqual(sixSetInput, fixture.MitamaOperator.CreateInputModel());

					MitamaSetInputModel twoSetInput = loadValidInputModel();
					fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "Before", twoSetInput);

					Assert.AreEqual(SetEffectMode.TwoSet, fixture.MitamaOperator.GetSetEffectMode());
					Assert.AreEqual("Before", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);
					assertInputEqual(twoSetInput, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		[TestMethod]
		public void ApplyFailureAfterSwitchingFromSixSetRollsBackToSixSet()
		{
			StaTestRunner.Run(() =>
			{
				using (var fixture = new ApplyFixture(checkpoint =>
				{
					if (checkpoint == SaveDataApplyCheckpoint.AfterApply)
					{
						throw new InvalidOperationException("Injected apply failure.");
					}
				}))
				{
					MitamaSetInputModel originalInput = createSixSetInputModel();
					fixture.MitamaOperator.ApplyInputModel(originalInput);
					MitamaSetInputModel previousInput = fixture.MitamaOperator.CreateInputModel();

					try
					{
						fixture.ApplyFunction.Apply(SaveDataLoadType.MitamaSet, "", loadValidInputModel());

						Assert.Fail("Apply failure was not detected.");
					}
					catch (InvalidOperationException ex)
					{
						Assert.AreEqual("Injected apply failure.", ex.Message);
					}

					assertInputEqual(previousInput, fixture.MitamaOperator.CreateInputModel());
					Assert.AreEqual(SetEffectMode.SixSet, fixture.MitamaOperator.GetSetEffectMode());
					Assert.IsTrue(fixture.SixSetEffectRadioButton.Checked);
					Assert.IsFalse(fixture.TwoSetEffectRadioButton.Checked);
					Assert.IsTrue(fixture.SetEffectComboBoxes[0].Enabled);
					Assert.IsFalse(fixture.SetEffectComboBoxes[1].Enabled);
					Assert.IsTrue(fixture.UniqueEffectComboBoxes.All(comboBox => !comboBox.Enabled));
					Assert.Contains(DisplayText.SPEED, fixture.SetEffectComboBoxes[0].Items);
					Assert.IsFalse(fixture.MitamaOperator.CreateInputModel().UniqueEffects.Any(
						effect => !string.IsNullOrEmpty(effect.Stat.Type)));
				}
			});
		}

		[TestMethod]
		public void ApplyFailureRollbackFailure()
		{
			StaTestRunner.Run(() =>
			{
				bool applyFailureReached = false;
				bool rollbackFailureReached = false;

				using (var fixture = new ApplyFixture(checkpoint =>
				{
					if (checkpoint == SaveDataApplyCheckpoint.AfterShikigamiSelection)
					{
						applyFailureReached = true;
						throw new InvalidOperationException("Injected apply failure.");
					}

					if (checkpoint == SaveDataApplyCheckpoint.BeforeRollbackRestore)
					{
						rollbackFailureReached = true;
						throw new InvalidOperationException("Injected rollback failure.");
					}
				}))
				{
					MitamaSetInputModel previousInput = fixture.MitamaOperator.CreateInputModel();
					MitamaSetInputModel target = loadValidInputModel();

					try
					{
						fixture.ApplyFunction.Apply(SaveDataLoadType.Build, "After", target);

						Assert.Fail("Rollback failure was not detected.");
					}
					catch (SaveDataRollbackException ex)
					{
						AggregateException errors = ex.InnerException as AggregateException
							?? throw new InvalidOperationException("Rollback failure did not contain aggregated errors.");

						Assert.IsNotNull(errors);
						Assert.HasCount(2, errors.InnerExceptions);
						Assert.AreEqual("Injected apply failure.", errors.InnerExceptions[0].Message);
						Assert.AreEqual("Injected rollback failure.", errors.InnerExceptions[1].Message);
					}

					Assert.IsTrue(applyFailureReached);
					Assert.IsTrue(rollbackFailureReached);

					// 式神だけ変更され、復元には失敗した状態を確認
					Assert.AreEqual("After", fixture.ShikigamiOperator.GetSelectedShikigami()?.Name);

					assertInputEqual(previousInput, fixture.MitamaOperator.CreateInputModel());
				}
			});
		}

		private static MitamaSetInputModel loadValidInputModel()
		{
			return MitamaSetConverter.ToInputModel(TestDataLoader.LoadValidMitamaSet());
		}

		private static MitamaSetInputModel createSixSetInputModel()
		{
			MitamaSetInputModel inputModel = loadValidInputModel();
			inputModel.SetEffectMode = SetEffectMode.SixSet;
			inputModel.SetEffects[0].Stat.Type = DisplayText.SPEED;
			inputModel.SetEffects[0].Stat.ValueText = "50";

			for (int i = 1; i < inputModel.SetEffects.Count; i++)
			{
				inputModel.SetEffects[i].Stat.Type = "";
				inputModel.SetEffects[i].Stat.ValueText = "0";
			}

			foreach (SetEffectInputModel uniqueEffect in inputModel.UniqueEffects)
			{
				uniqueEffect.Stat.Type = "";
				uniqueEffect.Stat.ValueText = "0";
			}

			return inputModel;
		}

		private static void assertInputEqual(MitamaSetInputModel expected, MitamaSetInputModel actual)
		{
			Assert.IsNotNull(expected);
			Assert.IsNotNull(actual);

			Assert.AreEqual(expected.SetEffectMode, actual.SetEffectMode);
			Assert.HasCount(expected.Mitamas.Count, actual.Mitamas);

			for (int i = 0; i < expected.Mitamas.Count; i++)
			{
				assertStatEqual(expected.Mitamas[i].MainStat, actual.Mitamas[i].MainStat);

				Assert.HasCount(expected.Mitamas[i].SubStat.Count, actual.Mitamas[i].SubStat);

				for (int j = 0; j < expected.Mitamas[i].SubStat.Count; j++)
				{
					assertStatEqual(expected.Mitamas[i].SubStat[j], actual.Mitamas[i].SubStat[j]);
				}
			}

			Assert.HasCount(expected.SetEffects.Count, actual.SetEffects);

			for (int i = 0; i < expected.SetEffects.Count; i++)
			{
				assertStatEqual(expected.SetEffects[i].Stat, actual.SetEffects[i].Stat);
			}

			Assert.HasCount(expected.UniqueEffects.Count, actual.UniqueEffects);

			for (int i = 0; i < expected.UniqueEffects.Count; i++)
			{
				assertStatEqual(expected.UniqueEffects[i].Stat, actual.UniqueEffects[i].Stat);
			}
		}

		private static void assertStatEqual(StatValueInputModel expected, StatValueInputModel actual)
		{
			Assert.AreEqual(expected.Type, actual.Type);
			Assert.AreEqual(expected.ValueText, actual.ValueText);
		}

		private sealed class ApplyFixture : IDisposable
		{
			private readonly List<Control> mControls = new List<Control>();

			public MitamaInputOperator MitamaOperator { get; }
			public ShikigamiSelectionOperator ShikigamiOperator { get; }
			public SaveDataApplyFunction ApplyFunction { get; }
			public RadioButton TwoSetEffectRadioButton { get; }
			public RadioButton SixSetEffectRadioButton { get; }
			public ComboBox[] SetEffectComboBoxes { get; }
			public ComboBox[] UniqueEffectComboBoxes { get; }

			public ApplyFixture(Action<SaveDataApplyCheckpoint> checkpoint)
			{
				Directory.CreateDirectory(AppPath.LogDirectoryPath);

				var tracker = new PerformanceTracker();
				var comboBoxOperator = new ComboBoxOperator(tracker);

				var slots = new MitamaSlotInputControl[6];

				for (int i = 0; i < slots.Length; i++)
				{
					var subStats = new SubStatInputControl[4];

					for (int j = 0; j < subStats.Length; j++)
					{
						subStats[j] = new SubStatInputControl
						{
							TypeComboBox = createComboBox(),
							ValueTextBox = createTextBox()
						};
					}

					slots[i] = new MitamaSlotInputControl
					{
						MainStatComboBox = createComboBox(),
						MainValueTextBox = createTextBox(),
						SubStats = subStats
					};
				}

				SetEffectComboBoxes = new ComboBox[3];
				UniqueEffectComboBoxes = new ComboBox[6];

				for (int i = 0; i < SetEffectComboBoxes.Length; i++)
				{
					SetEffectComboBoxes[i] = createComboBox();
				}

				for (int i = 0; i < UniqueEffectComboBoxes.Length; i++)
				{
					UniqueEffectComboBoxes[i] = createComboBox();
				}

				var radioPanel = new Panel();
				mControls.Add(radioPanel);
				TwoSetEffectRadioButton = new RadioButton { Checked = true };
				SixSetEffectRadioButton = new RadioButton();
				radioPanel.Controls.Add(TwoSetEffectRadioButton);
				radioPanel.Controls.Add(SixSetEffectRadioButton);

				var mitamaControls = new MitamaInputControlSet(
					slots,
					SetEffectComboBoxes,
					UniqueEffectComboBoxes,
					TwoSetEffectRadioButton,
					SixSetEffectRadioButton);

				MitamaOperator = new MitamaInputOperator(mitamaControls, comboBoxOperator, tracker);

				MitamaOperator.InitializeMainStatComboBoxes();
				MitamaOperator.InitializeSubStatComboBoxes();
				MitamaOperator.InitializeSetEffectComboBoxes();
				MitamaOperator.InitializeUniqueEffectComboBoxes();

				var shikigamiComboBox = createComboBox();
				var rarityComboBox = createComboBox();

				rarityComboBox.Items.AddRange(new object[]
				{
					DisplayText.RARITY_ALL,
					DisplayText.RARITY_UR,
					DisplayText.RARITY_SP,
					DisplayText.RARITY_SSR,
					DisplayText.RARITY_SR
				});

				rarityComboBox.SelectedIndex = 0;

				var shikigamiControls = new ShikigamiSelectionControlSet(shikigamiComboBox, rarityComboBox, createTextBox());

				ShikigamiOperator = new ShikigamiSelectionOperator(shikigamiControls, comboBoxOperator, tracker);

				ShikigamiOperator.SetShikigamiDisplayMember("Name");

				ShikigamiOperator.SetShikigamiItems(new List<ShikigamiDto>
				{
					new ShikigamiDto { Name = "Before", Rarity = DisplayText.RARITY_SSR },
					new ShikigamiDto { Name = "After", Rarity = DisplayText.RARITY_SSR }
				});

				ShikigamiOperator.TrySelectShikigami("Before");

				var shikigamiFunction = new ShikigamiSelectionFunction(ShikigamiOperator, tracker, source => { });

				ApplyFunction = new SaveDataApplyFunction(MitamaOperator, ShikigamiOperator, shikigamiFunction, tracker, checkpoint);
			}

			private ComboBox createComboBox()
			{
				var comboBox = new ComboBox();
				mControls.Add(comboBox);
				return comboBox;
			}

			private TextBox createTextBox()
			{
				var textBox = new TextBox();
				mControls.Add(textBox);
				return textBox;
			}

			public void Dispose()
			{
				foreach (Control control in mControls)
				{
					control.Dispose();
				}
			}
		}
	}
}
