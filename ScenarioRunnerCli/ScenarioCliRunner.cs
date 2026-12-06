using ScenarioRunner.Automation.Layout;
using ScenarioRunner.Automation.Model;
using ScenarioRunner.Execution;
using ScenarioRunner.Log;
using ScenarioRunner.ScenarioFormat;
using ScenarioRunner.Startup;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ScenarioRunnerCli
{
	public class ScenarioCliRunner
	{
		public bool Run(string scenarioPath, string guiExecutablePath, bool cleanupGuiOnExit = false)
		{
			return run(scenarioPath, guiExecutablePath, cleanupGuiOnExit, null, null);
		}

		public bool Run(
			string scenarioPath,
			string guiExecutablePath,
			bool cleanupGuiOnExit,
			string relativeScenarioPath,
			int sequence)
		{
			if (!isValidRelativeScenarioPath(relativeScenarioPath) || sequence <= 0)
			{
				throw new ArgumentException("Batch Scenario path or sequence is invalid.");
			}

			return run(scenarioPath, guiExecutablePath, cleanupGuiOnExit, relativeScenarioPath, sequence);
		}

		private static bool isValidRelativeScenarioPath(string relativeScenarioPath)
		{
			if (string.IsNullOrWhiteSpace(relativeScenarioPath) ||
				Path.IsPathRooted(relativeScenarioPath) ||
				relativeScenarioPath.Contains("\\") ||
				relativeScenarioPath.Contains(":"))
			{
				return false;
			}

			string[] pathSegments = relativeScenarioPath.Split('/');

			foreach (string pathSegment in pathSegments)
			{
				if (string.IsNullOrWhiteSpace(pathSegment) || pathSegment == "." || pathSegment == "..")
				{
					return false;
				}
			}

			return true;
		}

		private bool run(
			string scenarioPath,
			string guiExecutablePath,
			bool cleanupGuiOnExit,
			string relativeScenarioPath,
			int? sequence)
		{
			if (string.IsNullOrWhiteSpace(scenarioPath))
			{
				throw new ArgumentException("Scenario file path is empty.", nameof(scenarioPath));
			}

			string resolvedScenarioPath = Path.GetFullPath(scenarioPath);
			string resolvedGuiExecutablePath = GuiExecutablePathResolver.Resolve(guiExecutablePath);
			string logDirectoryPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");

			using (var logger = new ScenarioLogger(logDirectoryPath))
			{
				logger.LogWritten += Console.WriteLine;

				try
				{
					if (sequence.HasValue)
					{
						logger.ScenarioValidationStarted(resolvedScenarioPath, relativeScenarioPath, sequence.Value);
					}
					else
					{
						logger.ScenarioValidationStarted(resolvedScenarioPath);
					}

					var loader = new ScenarioLoader();
					Scenario scenario = loader.Load(resolvedScenarioPath);

					logger.ScenarioLoaded(scenario);

					WindowBounds guiBounds = createGuiBounds();
					var executor = new ScenarioExecutor(logger, resolvedGuiExecutablePath, guiBounds);
					var executionOptions = new ScenarioExecutionOptions(false, cleanupGuiOnExit, false);
					ScenarioExecutionResult result = executor.Execute(scenario, executionOptions);

					return result.IsSuccess;
				}
				catch (ScenarioValidationException ex)
				{
					logger.ScenarioValidationFailed(ex.Message);
					return false;
				}
				catch (Exception ex)
				{
					logger.Error(ex.Message);
					return false;
				}
			}
		}

		private static WindowBounds createGuiBounds()
		{
			Screen primaryScreen = Screen.PrimaryScreen;

			if (primaryScreen == null)
			{
				throw new InvalidOperationException("Primary screen could not be resolved.");
			}

			Rectangle workingArea = primaryScreen.WorkingArea;
			var workingAreaBounds = new WindowBounds(workingArea.X, workingArea.Y, workingArea.Width, workingArea.Height);
			var windowLayout = new ScenarioWindowLayout(workingAreaBounds);

			return windowLayout.GuiBounds;
		}
	}
}
