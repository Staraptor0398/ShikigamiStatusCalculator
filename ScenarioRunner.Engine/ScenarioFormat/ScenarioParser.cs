using System;
using System.Collections.Generic;
using System.Text;

namespace ScenarioRunner.ScenarioFormat
{
	public class ScenarioParser
	{
		public Scenario Parse(string filePath, IReadOnlyList<string> lines)
		{
			int startLine = -1;
			int endLine = -1;
			var steps = new List<ScenarioStep>();

			for (int i = 0; i < lines.Count; i++)
			{
				int lineNumber = i + 1;
				string rawText = lines[i];
				string line = rawText.Trim();

				if (string.IsNullOrWhiteSpace(line))
				{
					continue;
				}

				if (line.StartsWith("#"))
				{
					continue;
				}

				if (line == "START")
				{
					if (startLine != -1)
					{
						throw new FormatException($"START is duplicated at line {lineNumber}.");
					}

					startLine = lineNumber;
					continue;
				}

				if (line == "END")
				{
					if (endLine != -1)
					{
						throw new FormatException($"END is duplicated at line {lineNumber}.");
					}

					endLine = lineNumber;
					continue;
				}

				steps.Add(parseStep(lineNumber, rawText, line));
			}

			return new Scenario(filePath, startLine, endLine, steps);
		}

		private ScenarioStep parseStep(int lineNumber, string rawText, string line)
		{
			tokenize(lineNumber, line, out List<string> tokens, out List<bool> quotedTokens);

			if (tokens.Count == 0)
			{
				throw new FormatException($"Command is empty at line {lineNumber}.");
			}

			ScenarioCommandType commandType;
			int argumentStartIndex;

			if (matches(tokens, "LAUNCH", "GUI"))
			{
				commandType = ScenarioCommandType.LAUNCH_GUI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "OPEN", "GUI"))
			{
				commandType = ScenarioCommandType.OPEN_GUI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CLOSE", "GUI"))
			{
				commandType = ScenarioCommandType.CLOSE_GUI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CLOSE", "DIALOG"))
			{
				commandType = ScenarioCommandType.CLOSE_DIALOG;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "OPEN", "CLEAR", "DIALOG"))
			{
				commandType = ScenarioCommandType.OPEN_CLEAR_DIALOG;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CONFIRM", "DIALOG"))
			{
				commandType = ScenarioCommandType.CONFIRM_DIALOG;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CANCEL", "DIALOG"))
			{
				commandType = ScenarioCommandType.CANCEL_DIALOG;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "OPEN", "SHIKIGAMI", "REGISTER"))
			{
				commandType = ScenarioCommandType.OPEN_SHIKIGAMI_REGISTER;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "OPEN", "SHIKIGAMI", "EDIT"))
			{
				commandType = ScenarioCommandType.OPEN_SHIKIGAMI_EDIT;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "OPEN", "CALC", "DETAIL"))
			{
				commandType = ScenarioCommandType.OPEN_CALC_DETAIL;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CAPTURE", "INPUT"))
			{
				commandType = ScenarioCommandType.CAPTURE_INPUT;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CAPTURE", "CALC", "DETAIL"))
			{
				commandType = ScenarioCommandType.CAPTURE_CALC_DETAIL;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CLOSE", "CALC", "DETAIL"))
			{
				commandType = ScenarioCommandType.CLOSE_CALC_DETAIL;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "SEL", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.SELECT_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "SEL", "RARITY"))
			{
				commandType = ScenarioCommandType.SELECT_RARITY;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "SEL", "SET", "EFFECT", "MODE"))
			{
				commandType = ScenarioCommandType.SELECT_SET_EFFECT_MODE;
				argumentStartIndex = 4;
			}
			else if (matches(tokens, "REGISTER", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.REGISTER_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "EDIT", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.EDIT_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "EQUIP", "MITAMA"))
			{
				commandType = ScenarioCommandType.EQUIP_MITAMA;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "LOAD", "SAVED", "MITAMA"))
			{
				commandType = ScenarioCommandType.LOAD_SAVED_MITAMA;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "LOAD", "SAVED", "BUILD"))
			{
				commandType = ScenarioCommandType.LOAD_SAVED_BUILD;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "LOAD", "MITAMA"))
			{
				commandType = ScenarioCommandType.LOAD_MITAMA;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "LOAD", "BUILD"))
			{
				commandType = ScenarioCommandType.LOAD_BUILD;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "TRY", "LOAD", "MITAMA"))
			{
				commandType = ScenarioCommandType.TRY_LOAD_MITAMA;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "TRY", "LOAD", "BUILD"))
			{
				commandType = ScenarioCommandType.TRY_LOAD_BUILD;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "SAVE", "MITAMA"))
			{
				commandType = ScenarioCommandType.SAVE_MITAMA;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "SAVE", "BUILD"))
			{
				commandType = ScenarioCommandType.SAVE_BUILD;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "SAVE", "SNAPSHOT"))
			{
				commandType = ScenarioCommandType.SAVE_SNAPSHOT;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "COMPARE", "SAVED", "SNAPSHOT"))
			{
				commandType = ScenarioCommandType.COMPARE_SAVED_SNAPSHOT;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "COMPARE", "SNAPSHOT"))
			{
				commandType = ScenarioCommandType.COMPARE_SNAPSHOT;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CALC"))
			{
				commandType = ScenarioCommandType.CALCULATE;
				argumentStartIndex = 1;
			}
			// CLEAR SHIKIGAMI は CLEAR より先に判定する。
			// 順序を逆にすると CLEAR SHIKIGAMI が CLEAR + 引数として解釈される。
			else if (matches(tokens, "CLEAR", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.CLEAR_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CLEAR"))
			{
				commandType = ScenarioCommandType.CLEAR;
				argumentStartIndex = 1;
			}
			else if (matches(tokens, "RELOAD", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.RELOAD_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "BREAK", "SHIKIGAMI", "HEADER"))
			{
				commandType = ScenarioCommandType.BREAK_SHIKIGAMI_HEADER;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "REMOVE", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.REMOVE_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CREATE", "SHIKIGAMI", "BACKUP"))
			{
				commandType = ScenarioCommandType.CREATE_SHIKIGAMI_BACKUP;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "RECOVER", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.RECOVER_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			// CHECK CALC DETAIL UNCHANGED、CHECK CALC DETAIL、CHECK CALC の順に判定する。
			// 短いコマンドを先に判定すると、残りのキーワードが引数として解釈される。
			else if (matches(tokens, "CHECK", "CALC", "DETAIL", "UNCHANGED"))
			{
				commandType = ScenarioCommandType.CHECK_CALC_DETAIL_UNCHANGED;
				argumentStartIndex = 4;
			}
			else if (matches(tokens, "CHECK", "CALC", "DETAIL"))
			{
				commandType = ScenarioCommandType.CHECK_CALC_DETAIL;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CHECK", "CALC"))
			{
				commandType = ScenarioCommandType.CHECK_CALCULATION;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CHECK", "INPUT", "UNCHANGED"))
			{
				commandType = ScenarioCommandType.CHECK_INPUT_UNCHANGED;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CHECK", "SAVEDATA", "LEVEL"))
			{
				commandType = ScenarioCommandType.CHECK_SAVEDATA_LEVEL;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CHECK", "CLEARED"))
			{
				commandType = ScenarioCommandType.CHECK_CLEARED;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CHECK", "RARITY"))
			{
				commandType = ScenarioCommandType.CHECK_RARITY;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CHECK", "SET", "EFFECT", "MODE"))
			{
				commandType = ScenarioCommandType.CHECK_SET_EFFECT_MODE;
				argumentStartIndex = 4;
			}
			else if (matches(tokens, "CHECK", "SHIKIGAMI", "LIST"))
			{
				commandType = ScenarioCommandType.CHECK_SHIKIGAMI_LIST;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CHECK", "SHIKIGAMI", "SELECTION"))
			{
				if (tokens.Count == 4 && tokens[3] == "NONE" && !quotedTokens[3])
				{
					commandType = ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION_NONE;
				}
				else
				{
					commandType = ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION;
				}

				argumentStartIndex = 3;
			}
			else if (matches(tokens, "CHECK", "SHIKIGAMI"))
			{
				commandType = ScenarioCommandType.CHECK_SHIKIGAMI;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CHECK", "DIALOG"))
			{
				commandType = ScenarioCommandType.CHECK_DIALOG;
				argumentStartIndex = 2;
			}
			else if (matches(tokens, "CHECK", "SNAPSHOT", "COMPARISON"))
			{
				commandType = ScenarioCommandType.CHECK_SNAPSHOT_COMPARISON;
				argumentStartIndex = 3;
			}
			else if (matches(tokens, "WAIT", "SHIKIGAMI", "AUTO", "REPAIR"))
			{
				commandType = ScenarioCommandType.WAIT_SHIKIGAMI_AUTO_REPAIR;
				argumentStartIndex = 4;
			}
			else
			{
				throw new FormatException($"Unknown command at line {lineNumber}: {line}");
			}

			validateCommandTokens(lineNumber, rawText, quotedTokens, argumentStartIndex);
			validateQuotedArguments(lineNumber, rawText, commandType, tokens, quotedTokens);

			return new ScenarioStep(lineNumber, commandType, getArguments(tokens, argumentStartIndex), rawText);
		}

		private void tokenize(int lineNumber, string line, out List<string> tokens, out List<bool> quotedTokens)
		{
			tokens = new List<string>();
			quotedTokens = new List<bool>();

			var token = new StringBuilder();
			bool inQuotedString = false;
			bool hasToken = false;
			bool tokenIsQuoted = false;
			bool quoteClosed = false;

			for (int i = 0; i < line.Length; i++)
			{
				char c = line[i];

				if (c == '"')
				{
					if (!inQuotedString)
					{
						if (hasToken)
						{
							tokenIsQuoted = false;
						}
						else
						{
							tokenIsQuoted = true;
						}

						inQuotedString = true;
						hasToken = true;
						quoteClosed = false;
					}
					else
					{
						inQuotedString = false;
						quoteClosed = true;
					}

					continue;
				}

				if (char.IsWhiteSpace(c) && !inQuotedString)
				{
					if (hasToken)
					{
						tokens.Add(token.ToString());
						quotedTokens.Add(tokenIsQuoted);

						token.Clear();
						hasToken = false;
						tokenIsQuoted = false;
						quoteClosed = false;
					}

					continue;
				}

				if (!inQuotedString && quoteClosed)
				{
					tokenIsQuoted = false;
				}

				token.Append(c);
				hasToken = true;
			}

			if (inQuotedString)
			{
				throw new FormatException($"Quoted string is not closed at line {lineNumber}.");
			}

			if (hasToken)
			{
				tokens.Add(token.ToString());
				quotedTokens.Add(tokenIsQuoted);
			}
		}

		private void validateCommandTokens(int lineNumber, string rawText, IReadOnlyList<bool> quotedTokens, int commandTokenCount)
		{
			for (int i = 0; i < commandTokenCount; i++)
			{
				if (quotedTokens[i])
				{
					throw new FormatException($"Command keyword must not be enclosed in double quotes at line {lineNumber}: {rawText}");
				}
			}
		}

		private void validateQuotedArguments(int lineNumber, string rawText, ScenarioCommandType commandType, IReadOnlyList<string> tokens, IReadOnlyList<bool> quotedTokens)
		{
			switch (commandType)
			{
				case ScenarioCommandType.SELECT_SHIKIGAMI:
				case ScenarioCommandType.SELECT_RARITY:
				case ScenarioCommandType.CHECK_RARITY:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					break;

				case ScenarioCommandType.SELECT_SET_EFFECT_MODE:
				case ScenarioCommandType.CHECK_SET_EFFECT_MODE:
					requireUnquotedToken(lineNumber, rawText, quotedTokens, 4);
					break;

				case ScenarioCommandType.CHECK_SHIKIGAMI_LIST:
				case ScenarioCommandType.CHECK_SHIKIGAMI_SELECTION:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 3);
					break;

				case ScenarioCommandType.REGISTER_SHIKIGAMI:
				case ScenarioCommandType.EDIT_SHIKIGAMI:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					break;

				case ScenarioCommandType.EQUIP_MITAMA:
					validateEquipMitamaQuotedArguments(lineNumber, rawText, tokens, quotedTokens);
					break;

				case ScenarioCommandType.LOAD_MITAMA:
				case ScenarioCommandType.LOAD_BUILD:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					break;

				case ScenarioCommandType.TRY_LOAD_MITAMA:
				case ScenarioCommandType.TRY_LOAD_BUILD:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 3);
					break;

				case ScenarioCommandType.COMPARE_SNAPSHOT:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					requireQuotedToken(lineNumber, rawText, quotedTokens, 3);
					break;

				case ScenarioCommandType.REMOVE_SHIKIGAMI:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					break;

				case ScenarioCommandType.CHECK_DIALOG:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 2);
					break;

				case ScenarioCommandType.CHECK_SNAPSHOT_COMPARISON:
					requireQuotedToken(lineNumber, rawText, quotedTokens, 3);
					requireQuotedToken(lineNumber, rawText, quotedTokens, 4);
					break;
			}
		}

		private void validateEquipMitamaQuotedArguments(int lineNumber, string rawText, IReadOnlyList<string> tokens, IReadOnlyList<bool> quotedTokens)
		{
			if (tokens.Count <= 2)
			{
				return;
			}

			switch (tokens[2])
			{
				case "MAIN":
					requireQuotedToken(lineNumber, rawText, quotedTokens, 4);
					break;

				case "SUB":
					requireQuotedToken(lineNumber, rawText, quotedTokens, 5);
					requireQuotedToken(lineNumber, rawText, quotedTokens, 6);
					break;

				case "SET":
				case "UNIQUE":
					requireQuotedToken(lineNumber, rawText, quotedTokens, 4);
					break;
			}
		}

		private void requireQuotedToken(int lineNumber, string rawText, IReadOnlyList<bool> quotedTokens, int tokenIndex)
		{
			if (tokenIndex >= quotedTokens.Count)
			{
				return;
			}

			if (!quotedTokens[tokenIndex])
			{
				throw new FormatException($"String argument must be enclosed in double quotes at line {lineNumber}: {rawText}");
			}
		}

		private void requireUnquotedToken(int lineNumber, string rawText, IReadOnlyList<bool> quotedTokens, int tokenIndex)
		{
			if (tokenIndex >= quotedTokens.Count)
			{
				return;
			}

			if (quotedTokens[tokenIndex])
			{
				throw new FormatException($"Set effect mode must not be enclosed in double quotes at line {lineNumber}: {rawText}");
			}
		}

		private bool matches(IReadOnlyList<string> tokens, params string[] commandTokens)
		{
			if (tokens.Count < commandTokens.Length)
			{
				return false;
			}

			for (int i = 0; i < commandTokens.Length; i++)
			{
				if (tokens[i] != commandTokens[i])
				{
					return false;
				}
			}

			return true;
		}

		private IReadOnlyList<string> getArguments(IReadOnlyList<string> tokens, int startIndex)
		{
			var arguments = new List<string>();

			for (int i = startIndex; i < tokens.Count; i++)
			{
				arguments.Add(tokens[i]);
			}

			return arguments;
		}
	}
}
