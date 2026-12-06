using System;

namespace ScenarioRunnerCli
{
	public class CommandLineOptions
	{
		public string ScenarioPath { get; }
		public string ScenarioDirectoryPath { get; }
		public string GuiExecutablePath { get; }
		public bool ShowHelp { get; }
		public bool ShowCapabilities { get; }
		public bool ValidateOnly { get; }

		private CommandLineOptions(
			string scenarioPath,
			string scenarioDirectoryPath,
			string guiExecutablePath,
			bool showHelp,
			bool showCapabilities,
			bool validateOnly)
		{
			ScenarioPath = scenarioPath;
			ScenarioDirectoryPath = scenarioDirectoryPath;
			GuiExecutablePath = guiExecutablePath;
			ShowHelp = showHelp;
			ShowCapabilities = showCapabilities;
			ValidateOnly = validateOnly;
		}

		public static CommandLineOptions Parse(string[] args)
		{
			if (args == null)
			{
				throw new ArgumentNullException(nameof(args));
			}

			if (Array.Exists(args, isValidationOption))
			{
				return parseValidationOptions(args);
			}

			string scenarioPath = null;
			string scenarioDirectoryPath = null;
			string guiExecutablePath = null;
			bool showHelp = false;
			bool showCapabilities = false;

			for (int i = 0; i < args.Length; i++)
			{
				switch (args[i])
				{
					case "--run":
						scenarioPath = readValue(args, ref i, "--run");
						break;

					case "--run-directory":
						scenarioDirectoryPath = readValue(args, ref i, "--run-directory");
						break;

					case "--gui-path":
						guiExecutablePath = readValue(args, ref i, "--gui-path");
						break;

					case "--help":
					case "-h":
						showHelp = true;
						break;

					case "--capabilities":
						showCapabilities = true;
						break;

					default:
						throw new ArgumentException($"Unknown argument: {args[i]}");
				}
			}

			if (showCapabilities)
			{
				if (args.Length != 1)
				{
					throw new ArgumentException("--capabilities cannot be combined with other options.");
				}
			}
			else if (!showHelp)
			{
				bool hasScenarioPath = !string.IsNullOrWhiteSpace(scenarioPath);
				bool hasScenarioDirectoryPath = !string.IsNullOrWhiteSpace(scenarioDirectoryPath);

				if (!hasScenarioPath && !hasScenarioDirectoryPath)
				{
					throw new ArgumentException("Either --run or --run-directory is required.");
				}

				if (hasScenarioPath && hasScenarioDirectoryPath)
				{
					throw new ArgumentException("--run and --run-directory cannot be used together.");
				}
			}

			return new CommandLineOptions(
				scenarioPath,
				scenarioDirectoryPath,
				guiExecutablePath,
				showHelp,
				showCapabilities,
				false);
		}

		private static bool isValidationOption(string argument)
		{
			return argument == "--validate" ||
				argument == "--validate-directory";
		}

		private static CommandLineOptions parseValidationOptions(string[] args)
		{
			if (args.Length != 2 || !isValidationOption(args[0]))
			{
				throw new ArgumentException(
					"A validation option must be specified with a single path and cannot be combined with other options.");
			}

			string optionName = args[0];
			int index = 0;
			string path = readValue(args, ref index, optionName);

			if (path.StartsWith("-", StringComparison.Ordinal))
			{
				throw new ArgumentException($"A path is required for {optionName}.");
			}

			return new CommandLineOptions(
				optionName == "--validate" ? path : null,
				optionName == "--validate-directory" ? path : null,
				null,
				false,
				false,
				true);
		}

		private static string readValue(string[] args, ref int index, string optionName)
		{
			int valueIndex = index + 1;

			if (valueIndex >= args.Length || string.IsNullOrWhiteSpace(args[valueIndex]))
			{
				throw new ArgumentException($"A value is required for {optionName}.");
			}

			index = valueIndex;
			return args[valueIndex];
		}
	}
}
