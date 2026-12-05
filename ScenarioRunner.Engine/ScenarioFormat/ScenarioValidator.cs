using System;

namespace ScenarioRunner.ScenarioFormat
{
	public class ScenarioValidator
	{
		public void Validate(Scenario scenario)
		{
			if (scenario == null)
			{
				throw new ScenarioValidationException("Scenario is null.");
			}

			validateBoundary(scenario);
			validateStepRange(scenario);
			validateArguments(scenario);
		}

		private void validateBoundary(Scenario scenario)
		{
			if (scenario.StartLine == -1)
			{
				throw new ScenarioValidationException("START is not defined.");
			}
			if (scenario.EndLine == -1)
			{
				throw new ScenarioValidationException("END is not defined.");
			}

			if (scenario.StartLine > scenario.EndLine)
			{
				throw new ScenarioValidationException("END is defined before START.");
			}
		}

		private void validateStepRange(Scenario scenario)
		{
			foreach (ScenarioStep step in scenario.Steps)
			{
				if (step.LineNumber < scenario.StartLine)
				{
					throw new ScenarioValidationException($"Command is defined before START at line {step.LineNumber}: {step.RawText}");
				}

				if (step.LineNumber > scenario.EndLine)
				{
					throw new ScenarioValidationException($"Command is defined after END at line {step.LineNumber}: {step.RawText}");
				}
			}
		}

		private void validateArguments(Scenario scenario)
		{
			foreach (ScenarioStep step in scenario.Steps)
			{
				if (step.CommandType == ScenarioCommandType.EQUIP_MITAMA)
				{
					validateEquipMitamaArguments(step);
					continue;
				}

				if (step.CommandType == ScenarioCommandType.RECOVER_SHIKIGAMI)
				{
					validateRecoverShikigamiArguments(step);
					continue;
				}

				if (step.CommandType == ScenarioCommandType.SAVE_SNAPSHOT)
				{
					validateSaveSnapshotArguments(step);
					continue;
				}

				if (step.CommandType == ScenarioCommandType.CHECK_SAVEDATA_LEVEL)
				{
					validateSaveDataLevelArguments(step);
					continue;
				}

				if (step.CommandType == ScenarioCommandType.SELECT_RARITY || step.CommandType == ScenarioCommandType.CHECK_RARITY || step.CommandType == ScenarioCommandType.CHECK_SHIKIGAMI_LIST)
				{
					validateRarityArguments(step);
					continue;
				}

				if (step.CommandType == ScenarioCommandType.SELECT_SET_EFFECT_MODE ||
					step.CommandType == ScenarioCommandType.CHECK_SET_EFFECT_MODE)
				{
					validateSetEffectModeArguments(step);
					continue;
				}

				int expectedCount = getExpectedArgumentCount(step.CommandType);

				if (step.Arguments.Count < expectedCount)
				{
					throw new ScenarioValidationException($"Argument is missing at line {step.LineNumber}: {step.RawText}");
				}

				if (step.Arguments.Count > expectedCount)
				{
					throw new ScenarioValidationException($"Too many arguments at line {step.LineNumber}: {step.RawText}");
				}
			}
		}

		private void validateEquipMitamaArguments(ScenarioStep step)
		{
			if (step.Arguments.Count == 0)
			{
				throw new ScenarioValidationException($"Argument is missing at line {step.LineNumber}: {step.RawText}");
			}

			switch (step.Arguments[0])
			{
				case "MAIN":
					validateArgumentCount(step, 3, 3);
					validateIntegerRange(step, 1, 1, 6);
					break;
				case "SUB":
					validateArgumentCount(step, 3, 5);
					validateIntegerRange(step, 1, 1, 6);
					validateIntegerRange(step, 2, 1, 4);
					break;
				case "SET":
					validateArgumentCount(step, 3, 3);
					validateIntegerRange(step, 1, 1, 3);
					break;
				case "UNIQUE":
					validateArgumentCount(step, 3, 3);
					validateIntegerRange(step, 1, 1, 6);
					break;
				default:
					throw new ScenarioValidationException($"Unknown EQUIP MITAMA target at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateIntegerRange(ScenarioStep step, int argumentIndex, int minimum, int maximum)
		{
			string argument = step.Arguments[argumentIndex];

			if (!int.TryParse(argument, out int value) || value < minimum || value > maximum)
			{
				throw new ScenarioValidationException($"Argument must be an integer between {minimum} and {maximum} at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateRecoverShikigamiArguments(ScenarioStep step)
		{
			validateArgumentCount(step, 1, 1);

			switch (step.Arguments[0])
			{
				case "BROKEN":
				case "BACKUP":
					return;
				default:
					throw new ScenarioValidationException($"Unknown RECOVER SHIKIGAMI target at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateSaveSnapshotArguments(ScenarioStep step)
		{
			validateArgumentCount(step, 1, 1);

			switch (step.Arguments[0])
			{
				case "BASE":
				case "TARGET":
					return;
				default:
					throw new ScenarioValidationException($"Unknown SAVE SNAPSHOT target at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateSaveDataLevelArguments(ScenarioStep step)
		{
			validateArgumentCount(step, 1, 1);

			switch (step.Arguments[0])
			{
				case "NONE":
				case "MITAMA":
				case "BUILD":
				case "SNAPSHOT":
					return;

				default:
					throw new ScenarioValidationException($"Unknown CHECK SAVEDATA LEVEL target at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateRarityArguments(ScenarioStep step)
		{
			validateArgumentCount(step, 1, 1);

			switch (step.Arguments[0])
			{
				case "すべて":
				case "UR":
				case "SP":
				case "SSR":
				case "SR":
					return;

				default:
					throw new ScenarioValidationException($"Unknown rarity at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateSetEffectModeArguments(ScenarioStep step)
		{
			validateArgumentCount(step, 1, 1);

			switch (step.Arguments[0])
			{
				case "2":
				case "6":
					return;

				default:
					throw new ScenarioValidationException($"Unknown set effect mode at line {step.LineNumber}: {step.RawText}");
			}
		}

		private void validateArgumentCount(ScenarioStep step, int minimumCount, int maximumCount)
		{
			if (step.Arguments.Count < minimumCount)
			{
				throw new ScenarioValidationException($"Argument is missing at line {step.LineNumber}: {step.RawText}");
			}

			if (step.Arguments.Count > maximumCount)
			{
				throw new ScenarioValidationException($"Too many arguments at line {step.LineNumber}: {step.RawText}");
			}
		}

		private int getExpectedArgumentCount(ScenarioCommandType commandType)
		{
			switch (commandType)
			{
				case ScenarioCommandType.LAUNCH_GUI:
				case ScenarioCommandType.OPEN_GUI:
				case ScenarioCommandType.CLOSE_GUI:
				case ScenarioCommandType.CLOSE_DIALOG:
				case ScenarioCommandType.OPEN_CLEAR_DIALOG:
				case ScenarioCommandType.CONFIRM_DIALOG:
				case ScenarioCommandType.CANCEL_DIALOG:
				case ScenarioCommandType.OPEN_CALC_DETAIL:
				case ScenarioCommandType.CLOSE_CALC_DETAIL:
				case ScenarioCommandType.OPEN_SHIKIGAMI_REGISTER:
				case ScenarioCommandType.OPEN_SHIKIGAMI_EDIT:
				case ScenarioCommandType.SAVE_MITAMA:
				case ScenarioCommandType.SAVE_BUILD:
				case ScenarioCommandType.LOAD_SAVED_MITAMA:
				case ScenarioCommandType.LOAD_SAVED_BUILD:
				case ScenarioCommandType.COMPARE_SAVED_SNAPSHOT:
				case ScenarioCommandType.CALCULATE:
				case ScenarioCommandType.CLEAR:
				case ScenarioCommandType.CLEAR_SHIKIGAMI:
				case ScenarioCommandType.RELOAD_SHIKIGAMI:
				case ScenarioCommandType.BREAK_SHIKIGAMI_HEADER:
				case ScenarioCommandType.CREATE_SHIKIGAMI_BACKUP:
				case ScenarioCommandType.CHECK_CALCULATION:
				case ScenarioCommandType.CHECK_CALC_DETAIL:
				case ScenarioCommandType.CAPTURE_CALC_DETAIL:
				case ScenarioCommandType.CHECK_CALC_DETAIL_UNCHANGED:
				case ScenarioCommandType.CAPTURE_INPUT:
				case ScenarioCommandType.CHECK_INPUT_UNCHANGED:
				case ScenarioCommandType.CHECK_CLEARED:
				case ScenarioCommandType.CHECK_SHIKIGAMI:
				case ScenarioCommandType.WAIT_SHIKIGAMI_AUTO_REPAIR:
					return 0;

				case ScenarioCommandType.SELECT_SHIKIGAMI:
				case ScenarioCommandType.SELECT_RARITY:
				case ScenarioCommandType.SELECT_SET_EFFECT_MODE:
				case ScenarioCommandType.REGISTER_SHIKIGAMI:
				case ScenarioCommandType.EDIT_SHIKIGAMI:
				case ScenarioCommandType.LOAD_MITAMA:
				case ScenarioCommandType.LOAD_BUILD:
				case ScenarioCommandType.TRY_LOAD_MITAMA:
				case ScenarioCommandType.TRY_LOAD_BUILD:
				case ScenarioCommandType.CHECK_DIALOG:
				case ScenarioCommandType.REMOVE_SHIKIGAMI:
				case ScenarioCommandType.CHECK_RARITY:
				case ScenarioCommandType.CHECK_SET_EFFECT_MODE:
				case ScenarioCommandType.CHECK_SHIKIGAMI_LIST:
				case ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION:
				case ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION_NONE:
					return 1;

				case ScenarioCommandType.COMPARE_SNAPSHOT:
				case ScenarioCommandType.CHECK_SNAPSHOT_COMPARISON:
					return 2;

				default:
					throw new ArgumentOutOfRangeException(nameof(commandType), commandType, null);
			}
		}
	}
}
