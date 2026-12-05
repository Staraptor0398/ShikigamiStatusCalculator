using ScenarioRunner.ScenarioFormat;

namespace ScenarioRunnerTest.TestCase.ScenarioFormat
{
	[TestClass]
	public class ScenarioParser_Test
	{
		[TestMethod]
		public void Parse_SetEffectModeCommands()
		{
			var parser = new ScenarioParser();
			Scenario actual = parser.Parse("Test.scenario", new[]
			{
				"START",
				"OPEN GUI",
				"SEL SET EFFECT MODE 2",
				"SEL SET EFFECT MODE 6",
				"CHECK SET EFFECT MODE 2",
				"CHECK SET EFFECT MODE 6",
				"CLOSE GUI",
				"END"
			});

			Assert.HasCount(6, actual.Steps);

			ScenarioCommandType[] expectedTypes =
			{
				ScenarioCommandType.SELECT_SET_EFFECT_MODE,
				ScenarioCommandType.SELECT_SET_EFFECT_MODE,
				ScenarioCommandType.CHECK_SET_EFFECT_MODE,
				ScenarioCommandType.CHECK_SET_EFFECT_MODE
			};
			string[] expectedModes = { "2", "6", "2", "6" };
			string[] expectedRawText =
			{
				"SEL SET EFFECT MODE 2",
				"SEL SET EFFECT MODE 6",
				"CHECK SET EFFECT MODE 2",
				"CHECK SET EFFECT MODE 6"
			};

			for (int i = 0; i < expectedTypes.Length; i++)
			{
				ScenarioStep step = actual.Steps[i + 1];

				Assert.AreEqual(expectedTypes[i], step.CommandType);
				Assert.HasCount(1, step.Arguments);
				Assert.AreEqual(expectedModes[i], step.Arguments[0]);
				Assert.AreEqual(i + 3, step.LineNumber);
				Assert.AreEqual(expectedRawText[i], step.RawText);
			}
		}

		[TestMethod]
		[DataRow("sel SET EFFECT MODE 2")]
		[DataRow("SEL set EFFECT MODE 2")]
		[DataRow("check SET EFFECT MODE 2")]
		[DataRow("CHECK SET Effect MODE 2")]
		[DataRow("SEL SET EFFECT MOD 2")]
		[DataRow("CHECK SET EFFECT MOD 2")]
		[DataRow("\"SEL\" SET EFFECT MODE 2")]
		[DataRow("\"CHECK\" SET EFFECT MODE 2")]
		[DataRow("CHECK SET \"EFFECT\" MODE 2")]
		[DataRow("SEL SET EFFECT MODE \"2\"")]
		[DataRow("CHECK SET EFFECT MODE \"6\"")]
		[DataRow("SEL SET EFFECT MODE \"2")]
		[DataRow("CHECK SET EFFECT MODE \"6")]
		public void Parse_SetEffectModeInvalidCommands(string command)
		{
			assertParseFails(command);
		}

		[TestMethod]
		public void Parse_DialogDecisionCommands()
		{
			var parser = new ScenarioParser();
			Scenario scenario = parser.Parse("Test.scenario", new[]
			{
				"START",
				"OPEN CLEAR DIALOG",
				"CONFIRM DIALOG",
				"CANCEL DIALOG",
				"END"
			});

			Assert.AreEqual(3, scenario.Steps.Count);
			Assert.AreEqual(ScenarioCommandType.OPEN_CLEAR_DIALOG, scenario.Steps[0].CommandType);
			Assert.AreEqual(ScenarioCommandType.CONFIRM_DIALOG, scenario.Steps[1].CommandType);
			Assert.AreEqual(ScenarioCommandType.CANCEL_DIALOG, scenario.Steps[2].CommandType);
			foreach (ScenarioStep step in scenario.Steps)
			{
				Assert.AreEqual(0, step.Arguments.Count);
			}
		}

		[TestMethod]
		public void Parse_ValidScenario()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"SEL SHIKIGAMI \"願紡縁結神\"",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);

			Assert.AreEqual(1, actual.StartLine);
			Assert.AreEqual(3, actual.EndLine);
			Assert.AreEqual(1, actual.Steps.Count);
			Assert.AreEqual(2, actual.Steps[0].LineNumber);
			Assert.AreEqual(ScenarioCommandType.SELECT_SHIKIGAMI, actual.Steps[0].CommandType);
			Assert.AreEqual(1, actual.Steps[0].Arguments.Count);
			Assert.AreEqual("願紡縁結神", actual.Steps[0].Arguments[0]);
		}

		[TestMethod]
		public void Parse_CheckCleared()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"CHECK CLEARED",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);
			ScenarioStep step = actual.Steps[0];

			Assert.AreEqual(ScenarioCommandType.CHECK_CLEARED, step.CommandType);
			Assert.AreEqual(0, step.Arguments.Count);
		}

		[TestMethod]
		public void Parse_SaveCommands()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"SAVE MITAMA",
				"SAVE BUILD",
				"SAVE SNAPSHOT BASE",
				"SAVE SNAPSHOT TARGET",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);

			Assert.AreEqual(4, actual.Steps.Count);

			Assert.AreEqual(ScenarioCommandType.SAVE_MITAMA, actual.Steps[0].CommandType);
			Assert.AreEqual(0, actual.Steps[0].Arguments.Count);

			Assert.AreEqual(ScenarioCommandType.SAVE_BUILD, actual.Steps[1].CommandType);
			Assert.AreEqual(0, actual.Steps[1].Arguments.Count);

			Assert.AreEqual(ScenarioCommandType.SAVE_SNAPSHOT, actual.Steps[2].CommandType);
			Assert.AreEqual(1, actual.Steps[2].Arguments.Count);
			Assert.AreEqual("BASE", actual.Steps[2].Arguments[0]);

			Assert.AreEqual(ScenarioCommandType.SAVE_SNAPSHOT, actual.Steps[3].CommandType);
			Assert.AreEqual(1, actual.Steps[3].Arguments.Count);
			Assert.AreEqual("TARGET", actual.Steps[3].Arguments[0]);
		}

		[TestMethod]
		public void Parse_LoadSavedCommands()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"LOAD SAVED MITAMA",
				"LOAD SAVED BUILD",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);

			Assert.AreEqual(2, actual.Steps.Count);

			Assert.AreEqual(ScenarioCommandType.LOAD_SAVED_MITAMA, actual.Steps[0].CommandType);
			Assert.AreEqual(0, actual.Steps[0].Arguments.Count);

			Assert.AreEqual(ScenarioCommandType.LOAD_SAVED_BUILD, actual.Steps[1].CommandType);
			Assert.AreEqual(0, actual.Steps[1].Arguments.Count);
		}

		[TestMethod]
		public void Parse_CompareSavedSnapshot()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"COMPARE SAVED SNAPSHOT",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);
			ScenarioStep step = actual.Steps[0];

			Assert.AreEqual(ScenarioCommandType.COMPARE_SAVED_SNAPSHOT, step.CommandType);
			Assert.AreEqual(0, step.Arguments.Count);
		}

		[TestMethod]
		public void Parse_UnquotedString()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"SEL SHIKIGAMI 願紡縁結神",
				"END"
			};

			try
			{
				parser.Parse("Test.scenario", lines);
				Assert.Fail("FormatException was not thrown.");
			}
			catch (FormatException ex)
			{
				Assert.AreEqual("String argument must be enclosed in double quotes at line 2: SEL SHIKIGAMI 願紡縁結神", ex.Message);
			}
		}

		[TestMethod]
		public void Parse_UnclosedQuotedString()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"SEL SHIKIGAMI \"願紡縁結神",
				"END"
			};

			try
			{
				parser.Parse("Test.scenario", lines);
				Assert.Fail("FormatException was not thrown.");
			}
			catch (FormatException ex)
			{
				Assert.AreEqual("Quoted string is not closed at line 2.", ex.Message);
			}
		}

		[TestMethod]
		public void Parse_EquipMitamaSub_EmptyQuotedStat()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"EQUIP MITAMA SUB 2 1 \"\" \"5\"",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);
			ScenarioStep step = actual.Steps[0];

			Assert.AreEqual(ScenarioCommandType.EQUIP_MITAMA, step.CommandType);
			Assert.AreEqual(5, step.Arguments.Count);
			Assert.AreEqual("SUB", step.Arguments[0]);
			Assert.AreEqual("2", step.Arguments[1]);
			Assert.AreEqual("1", step.Arguments[2]);
			Assert.AreEqual(string.Empty, step.Arguments[3]);
			Assert.AreEqual("5", step.Arguments[4]);
		}

		[TestMethod]
		public void Parse_ClearShikigami()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"CLEAR SHIKIGAMI",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);
			ScenarioStep step = actual.Steps[0];

			Assert.AreEqual(ScenarioCommandType.CLEAR_SHIKIGAMI, step.CommandType);
			Assert.AreEqual(0, step.Arguments.Count);
		}

		[TestMethod]
		public void Parse_CalculationDetailCommands()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"OPEN CALC DETAIL",
				"CHECK CALC DETAIL",
				"CLOSE CALC DETAIL",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);

			Assert.AreEqual(3, actual.Steps.Count);

			Assert.AreEqual(ScenarioCommandType.OPEN_CALC_DETAIL, actual.Steps[0].CommandType);
			Assert.AreEqual(0, actual.Steps[0].Arguments.Count);

			Assert.AreEqual(ScenarioCommandType.CHECK_CALC_DETAIL, actual.Steps[1].CommandType);
			Assert.AreEqual(0, actual.Steps[1].Arguments.Count);

			Assert.AreEqual(ScenarioCommandType.CLOSE_CALC_DETAIL, actual.Steps[2].CommandType);
			Assert.AreEqual(0, actual.Steps[2].Arguments.Count);
		}

		[TestMethod]
		public void Parse_InputStateCommands()
		{
			var parser = new ScenarioParser();
			Scenario scenario = parser.Parse("Test.scenario", new[]
			{
				"START",
				"CAPTURE INPUT",
				"CHECK INPUT UNCHANGED",
				"END"
			});

			Assert.AreEqual(2, scenario.Steps.Count);
			Assert.AreEqual(ScenarioCommandType.CAPTURE_INPUT, scenario.Steps[0].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_INPUT_UNCHANGED, scenario.Steps[1].CommandType);

			foreach (ScenarioStep step in scenario.Steps)
			{
				Assert.AreEqual(0, step.Arguments.Count);
			}
		}

		[TestMethod]
		public void Parse_CalculationDetailCaptureCommands()
		{
			var parser = new ScenarioParser();
			Scenario scenario = parser.Parse("Test.scenario", new[]
			{
				"START",
				"CHECK CALC",
				"CHECK CALC DETAIL",
				"CAPTURE CALC DETAIL",
				"CHECK CALC DETAIL UNCHANGED",
				"END"
			});

			Assert.AreEqual(4, scenario.Steps.Count);
			Assert.AreEqual(ScenarioCommandType.CHECK_CALCULATION, scenario.Steps[0].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_CALC_DETAIL, scenario.Steps[1].CommandType);
			Assert.AreEqual(ScenarioCommandType.CAPTURE_CALC_DETAIL, scenario.Steps[2].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_CALC_DETAIL_UNCHANGED, scenario.Steps[3].CommandType);
			foreach (ScenarioStep step in scenario.Steps)
			{
				Assert.AreEqual(0, step.Arguments.Count);
			}
		}

		[TestMethod]
		public void Parse_CheckSaveDataLevel()
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				"CHECK SAVEDATA LEVEL NONE",
				"CHECK SAVEDATA LEVEL MITAMA",
				"CHECK SAVEDATA LEVEL BUILD",
				"CHECK SAVEDATA LEVEL SNAPSHOT",
				"END"
			};

			Scenario actual = parser.Parse("Test.scenario", lines);

			Assert.AreEqual(4, actual.Steps.Count);

			Assert.AreEqual(ScenarioCommandType.CHECK_SAVEDATA_LEVEL, actual.Steps[0].CommandType);
			Assert.AreEqual(1, actual.Steps[0].Arguments.Count);
			Assert.AreEqual("NONE", actual.Steps[0].Arguments[0]);

			Assert.AreEqual(ScenarioCommandType.CHECK_SAVEDATA_LEVEL, actual.Steps[1].CommandType);
			Assert.AreEqual(1, actual.Steps[1].Arguments.Count);
			Assert.AreEqual("MITAMA", actual.Steps[1].Arguments[0]);

			Assert.AreEqual(ScenarioCommandType.CHECK_SAVEDATA_LEVEL, actual.Steps[2].CommandType);
			Assert.AreEqual(1, actual.Steps[2].Arguments.Count);
			Assert.AreEqual("BUILD", actual.Steps[2].Arguments[0]);

			Assert.AreEqual(ScenarioCommandType.CHECK_SAVEDATA_LEVEL, actual.Steps[3].CommandType);
			Assert.AreEqual(1, actual.Steps[3].Arguments.Count);
			Assert.AreEqual("SNAPSHOT", actual.Steps[3].Arguments[0]);
		}

		[TestMethod]
		[DataRow("\"CALC\"")]
		[DataRow("\"SEL\" SHIKIGAMI \"願紡縁結神\"")]
		[DataRow("SEL \"SHIKIGAMI\" \"願紡縁結神\"")]
		[DataRow("\"CHECK\" \"CALC\"")]
		[DataRow("EQUIP \"MITAMA\" MAIN 2 \"追加攻撃力\"")]
		public void Parse_QuotedCommandKeyword(string command)
		{
			var parser = new ScenarioParser();
			string[] lines =
			{
				"START",
				command,
				"END"
			};

			try
			{
				parser.Parse("Test.scenario", lines);
				Assert.Fail("FormatException was not thrown.");
			}
			catch (FormatException ex)
			{
				Assert.AreEqual($"Command keyword must not be enclosed in double quotes at line 2: {command}", ex.Message);
			}
		}

		[TestMethod]
		public void Parse_RarityFilterCommands()
		{
			var parser = new ScenarioParser();

			Scenario scenario = parser.Parse("Test.scenario", new[]
			{
				"START",
				"SEL RARITY \"SSR\"",
				"CHECK RARITY \"SSR\"",
				"CHECK SHIKIGAMI LIST \"SSR\"",
				"CHECK SHIKIGAMI SELECTION \"NONE\"",
				"CHECK SHIKIGAMI SELECTION NONE",
				"END"
			});

			Assert.AreEqual(5, scenario.Steps.Count);

			Assert.AreEqual(ScenarioCommandType.SELECT_RARITY, scenario.Steps[0].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_RARITY, scenario.Steps[1].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_SHIKIGAMI_LIST, scenario.Steps[2].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION, scenario.Steps[3].CommandType);
			Assert.AreEqual(ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION_NONE, scenario.Steps[4].CommandType);

			foreach (ScenarioStep step in scenario.Steps)
			{
				Assert.AreEqual(1, step.Arguments.Count);
			}

			Assert.AreEqual("SSR", scenario.Steps[0].Arguments[0]);
			Assert.AreEqual("SSR", scenario.Steps[1].Arguments[0]);
			Assert.AreEqual("SSR", scenario.Steps[2].Arguments[0]);
			Assert.AreEqual("NONE", scenario.Steps[3].Arguments[0]);
			Assert.AreEqual("NONE", scenario.Steps[4].Arguments[0]);
		}

		[TestMethod]
		[DataRow("SEL RARITY SSR")]
		[DataRow("CHECK RARITY SSR")]
		[DataRow("CHECK SHIKIGAMI LIST SSR")]
		[DataRow("CHECK SHIKIGAMI SELECTION 大天狗")]
		public void Parse_RarityFilterUnquotedArguments(string command)
		{
			var parser = new ScenarioParser();

			try
			{
				parser.Parse("Test.scenario", new[]
				{
					"START",
					command,
					"END"
				});

				Assert.Fail("FormatException was not thrown.");
			}
			catch (FormatException ex)
			{
				Assert.AreEqual($"String argument must be enclosed in double quotes at line 2: {command}", ex.Message);
			}
		}

		private void assertParseFails(string command)
		{
			var parser = new ScenarioParser();

			try
			{
				parser.Parse("Test.scenario", new[]
				{
					"START",
					command,
					"END"
				});
				Assert.Fail("FormatException was not thrown.");
			}
			catch (FormatException)
			{
			}
		}
	}
}
