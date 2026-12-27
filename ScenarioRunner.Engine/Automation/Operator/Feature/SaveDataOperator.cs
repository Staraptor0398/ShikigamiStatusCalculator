using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using ScenarioRunner.Automation.Definition;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Execution;
using ScenarioRunner.Log;
using ScenarioRunner.Waiting;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ScenarioRunner.Automation.Operator.Feature
{
	public class SaveDataOperator
	{
		private const string MITAMA_SAVE_TYPE = "御魂セット保存データ";
		private const string BUILD_SAVE_TYPE = "ビルド保存データ";
		private const string SNAPSHOT_SAVE_TYPE = "計算結果スナップショット";

		private const string MITAMA_EXTENSION = ".mitama.json";
		private const string BUILD_EXTENSION = ".build.json";
		private const string SNAPSHOT_EXTENSION = ".snapshot.json";

		private const int WAIT_TIMEOUT_MS = 5000;
		private const int WAIT_INTERVAL_MS = 100;

		private readonly ScenarioLogger mLogger;

		private readonly ButtonOperator mButtonOperator;
		private readonly ComboBoxOperator mComboBoxOperator;
		private readonly TextBoxOperator mTextBoxOperator;
		private readonly FileDialogOperator mFileDialogOperator;
		private readonly GuiOperator mGuiOperator;

		private readonly WindowWaiter mWindowWaiter;
		private readonly ProcessWindowWaiter mProcessWindowWaiter;
		private readonly FileDialogWaiter mFileDialogWaiter;

		public SaveDataOperator(ScenarioLogger logger)
		{
			if (logger == null)
			{
				throw new ArgumentNullException(nameof(logger));
			}

			mLogger = logger;

			mButtonOperator = new ButtonOperator();
			mComboBoxOperator = new ComboBoxOperator();
			mTextBoxOperator = new TextBoxOperator();
			mFileDialogOperator = new FileDialogOperator();
			mGuiOperator = new GuiOperator();

			mWindowWaiter = new WindowWaiter();
			mProcessWindowWaiter = new ProcessWindowWaiter(mLogger);
			mFileDialogWaiter = new FileDialogWaiter(mLogger);
		}

		public void LoadMitama(ScenarioExecutionContext context, string filePath)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			load(context, MITAMA_SAVE_TYPE, context.ResolvePath(filePath));
		}

		public void LoadBuild(ScenarioExecutionContext context, string filePath)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			load(context, BUILD_SAVE_TYPE, context.ResolvePath(filePath));
		}

		public void TryLoadMitama(ScenarioExecutionContext context, string filePath)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			load(context, MITAMA_SAVE_TYPE, context.ResolvePath(filePath), false);
		}

		public void TryLoadBuild(ScenarioExecutionContext context, string filePath)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			load(context, BUILD_SAVE_TYPE, context.ResolvePath(filePath), false);
		}

		public void LoadSavedMitama(ScenarioExecutionContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			validateSavedFilePath(context.SavedMitamaFilePath, "Mitama");

			load(context, MITAMA_SAVE_TYPE, context.SavedMitamaFilePath);
		}

		public void LoadSavedBuild(ScenarioExecutionContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			validateSavedFilePath(context.SavedBuildFilePath, "Build");

			load(context, BUILD_SAVE_TYPE, context.SavedBuildFilePath);
		}

		public void SaveMitama(ScenarioExecutionContext context)
		{
			string filePath = save(context, MITAMA_SAVE_TYPE, "Mitama", MITAMA_EXTENSION);

			context.SavedMitamaFilePath = filePath;
		}

		public void SaveBuild(ScenarioExecutionContext context)
		{
			string filePath = save(context, BUILD_SAVE_TYPE, "Build", BUILD_EXTENSION);

			context.SavedBuildFilePath = filePath;
		}

		public void SaveSnapshot(ScenarioExecutionContext context, string target)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			switch (target)
			{
				case "BASE":
					context.SavedSnapshotBaseFilePath = save(context, SNAPSHOT_SAVE_TYPE, "Snapshot_BASE", SNAPSHOT_EXTENSION);
					break;
				case "TARGET":
					context.SavedSnapshotTargetFilePath = save(context, SNAPSHOT_SAVE_TYPE, "Snapshot_TARGET", SNAPSHOT_EXTENSION);
					break;
				default:
					throw new InvalidOperationException($"Unknown snapshot target: {target}");
			}
		}

		public void CheckSaveDataLevel(ScenarioExecutionContext context, string expectedLevel)
		{
			validateContext(context);

			GuiSession session = context.GuiSession;

			AutomationElement saveButton = mGuiOperator.GetMainElement(session, AutomationIds.MainForm.SAVE, ControlType.Button);

			bool saveEnabled = saveButton.Properties.IsEnabled.ValueOrDefault;

			if (expectedLevel == "NONE")
			{
				if (saveEnabled)
				{
					throw new InvalidOperationException("SaveData level mismatch. Expected=NONE, but save operation is enabled.");
				}

				return;
			}

			if (!saveEnabled)
			{
				throw new InvalidOperationException($"SaveData level mismatch. Expected={expectedLevel}, but save operation is disabled.");
			}

			IReadOnlyList<string> expectedSaveTypes = getExpectedSaveTypes(expectedLevel);

			mButtonOperator.PostClick(saveButton);

			Window saveDialog = getSaveDialog(session);

			ValidateWithDialogCleanup(
				expectedLevel,
				() =>
				{
					IReadOnlyList<string> actualSaveTypes =
						mComboBoxOperator.GetItems(
							saveDialog,
							AutomationIds.SaveDataSaveDialog.SAVE_TYPE);

					if (!actualSaveTypes.SequenceEqual(expectedSaveTypes))
					{
						throw new InvalidOperationException(
							$"SaveData level mismatch. " +
							$"Expected={expectedLevel}, " +
							$"ExpectedSaveTypes=[{string.Join(", ", expectedSaveTypes)}], " +
							$"ActualSaveTypes=[{string.Join(", ", actualSaveTypes)}]");
					}
				},
				() => mButtonOperator.Click(
					saveDialog,
					AutomationIds.SaveDataSaveDialog.CANCEL),
				() => mWindowWaiter.WaitForWindowClosed(saveDialog));
		}

		internal static void ValidateWithDialogCleanup(string expectedLevel, Action validate, Action cancel, Action waitForWindowClosed)
		{
			Exception validationError = null;

			try
			{
				validate();
			}
			catch (Exception ex)
			{
				validationError = ex;
			}

			try
			{
				cancel();

				waitForWindowClosed();
			}
			catch (Exception ex)
			{
				if (validationError != null)
				{
					throw new AggregateException(
						$"SaveDataOperator.CheckSaveDataLevel failed during validation and dialog cleanup. ExpectedLevel={expectedLevel}.",
						validationError,
						ex);
				}

				throw new InvalidOperationException(
					$"SaveDataOperator.CheckSaveDataLevel failed during dialog cleanup. ExpectedLevel={expectedLevel}. {ex.Message}",
					ex);
			}

			if (validationError != null)
			{
				System.Runtime.ExceptionServices.ExceptionDispatchInfo
					.Capture(validationError)
					.Throw();
			}
		}

		private void load(ScenarioExecutionContext context, string loadType, string filePath, bool waitForCompletion = true)
		{
			validateContext(context);
			validateLoadFilePath(filePath);

			GuiSession session = context.GuiSession;

			var stopwatch = Stopwatch.StartNew();
			var timings = new List<string>();

			long previousElapsedMs = 0;
			string stage = "GetMainLoadElement";
			bool completed = false;

			try
			{
				AutomationElement mainLoadButton = mGuiOperator.GetMainElement(session, AutomationIds.MainForm.LOAD, ControlType.Button);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "PostClickLoad";

				mButtonOperator.PostClick(mainLoadButton);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "GetLoadDialog";

				Window loadDialog = getLoadDialog(session);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "GetLoadControls";

				var elementMap = new AutomationElementMap(loadDialog.FindAllChildren());

				AutomationElement loadTypeElement = elementMap.Get(AutomationIds.SaveDataLoadDialog.LOAD_TYPE, ControlType.ComboBox);
				AutomationElement browseButton = elementMap.Get(AutomationIds.SaveDataLoadDialog.BROWSE, ControlType.Button);
				AutomationElement loadButton = elementMap.Get(AutomationIds.SaveDataLoadDialog.LOAD, ControlType.Button);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "SelectLoadType";

				selectLoadType(loadTypeElement, loadType);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "OpenFileDialog";

				mButtonOperator.PostClick(browseButton);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "WaitForFileDialog";

				FileDialogElements fileDialogElements = mFileDialogWaiter.WaitForFileDialog(session, loadDialog);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "SelectLoadFile";

				mFileDialogOperator.SelectLoadFile(fileDialogElements, filePath);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "ExecuteLoad";

				mButtonOperator.PostClick(loadButton);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				stage = "WaitForLoadDialogClosed";

				mWindowWaiter.WaitForWindowClosed(loadDialog);

				addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);

				if (waitForCompletion)
				{
					stage = "WaitForLoadCompleted";

					waitForLoadCompleted(mainLoadButton);

					addLoadStageTiming(timings, stopwatch, ref previousElapsedMs, stage);
				}

				completed = true;
				stage = "Completed";
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException($"SaveDataOperator.load failed at stage '{stage}': " + $"LoadType={loadType}, " + $"FilePath={filePath}. " + $"{ex.Message}", ex);
			}
			finally
			{
				stopwatch.Stop();

				long pendingMs = stopwatch.ElapsedMilliseconds - previousElapsedMs;

				try
				{
					mLogger.Write(
						$"[Timing] SaveDataOperator.load " +
						$"LoadType={loadType} " +
						$"Result={(completed ? "PASS" : "FAIL")} " +
						$"Stage={stage} " +
						$"TotalMs={stopwatch.ElapsedMilliseconds} " +
						$"{string.Join(" ", timings)} " +
						$"PendingMs={pendingMs}");
				}
				catch
				{
					// 調査ログの出力失敗でシナリオの実行結果を変更しない。
				}
			}
		}

		private string save(ScenarioExecutionContext context, string saveType, string fileNameSuffix, string extension)
		{
			validateContext(context);

			string filePath = createUniqueSaveFilePath(context, fileNameSuffix, extension);

			GuiSession session = context.GuiSession;

			string stage = "OpenSaveDialog";

			try
			{
				AutomationElement mainSaveButton = mGuiOperator.GetMainElement(session, AutomationIds.MainForm.SAVE, ControlType.Button);

				mButtonOperator.PostClick(mainSaveButton);

				Window saveDialog = getSaveDialog(session);

				stage = "GetSaveControls";

				var elementMap = new AutomationElementMap(saveDialog.FindAllChildren());

				AutomationElement saveTypeElement = elementMap.Get(AutomationIds.SaveDataSaveDialog.SAVE_TYPE, ControlType.ComboBox);
				AutomationElement browseButton = elementMap.Get(AutomationIds.SaveDataSaveDialog.BROWSE, ControlType.Button);
				AutomationElement filePathElement = elementMap.Get(AutomationIds.SaveDataSaveDialog.FILE_PATH);
				AutomationElement saveButton = elementMap.Get(AutomationIds.SaveDataSaveDialog.SAVE, ControlType.Button);

				stage = "SelectSaveType";

				selectSaveType(saveTypeElement, saveType);

				stage = "SelectSaveFile";

				mButtonOperator.PostClick(browseButton);

				FileDialogElements fileDialogElements = mFileDialogWaiter.WaitForFileDialog(session, saveDialog);

				mFileDialogOperator.SelectSaveFile(fileDialogElements, filePath);

				stage = "WaitForFilePath";

				waitForFilePath(filePathElement, filePath);

				stage = "ExecuteSave";

				mButtonOperator.PostClick(saveButton);

				stage = "WaitForSaveDialogClosed";

				mWindowWaiter.WaitForWindowClosed(saveDialog);

				stage = "WaitForFileCreated";

				waitForFileCreated(filePath);

				return filePath;
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException($"SaveDataOperator.save failed at stage '{stage}': " + $"SaveType={saveType}, " + $"FilePath={filePath}. " + $"{ex.Message}", ex);
			}
		}

		private void selectLoadType(AutomationElement loadTypeElement, string loadType)
		{
			mComboBoxOperator.SelectItem(loadTypeElement, loadType);
		}

		private void selectSaveType(AutomationElement saveTypeElement, string saveType)
		{
			mComboBoxOperator.SelectItem(saveTypeElement, saveType);
		}

		private string createUniqueSaveFilePath(ScenarioExecutionContext context, string fileNameSuffix, string extension)
		{
			string scenarioName = Path.GetFileNameWithoutExtension(context.ScenarioPath);

			string directoryPath = Path.Combine(Path.GetTempPath(), "ShikigamiStatusCalculator", "ScenarioRunner", scenarioName);

			Directory.CreateDirectory(directoryPath);

			string fileName = $"{scenarioName}_{fileNameSuffix}_" + $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_" + $"{Guid.NewGuid():N}{extension}";

			return Path.Combine(directoryPath, fileName);
		}

		private void waitForFilePath(AutomationElement filePathElement, string expectedFilePath)
		{
			TimeBudget budget = TimeBudget.Start(WAIT_TIMEOUT_MS);

			WaitForFilePath(
				() => mTextBoxOperator.GetText(filePathElement),
				expectedFilePath,
				budget,
				PollingWaiter.Default);
		}

		internal static void WaitForFilePath(Func<string> getFilePath, string expectedFilePath, TimeBudget budget, PollingWaiter waiter)
		{
			string actualFilePath = "";
			bool observed = false;

			bool completed = waiter.Wait(() =>
			{
				actualFilePath = getFilePath();
				observed = true;

				return string.Equals(
					actualFilePath,
					expectedFilePath,
					StringComparison.OrdinalIgnoreCase);
			}, budget, WAIT_INTERVAL_MS);

			if (completed)
			{
				return;
			}

			string actual = observed ? actualFilePath : "<not observed>";

			throw new InvalidOperationException($"SaveData file path was not selected correctly within {WAIT_TIMEOUT_MS} ms. " + $"Expected={expectedFilePath}, Actual={actual}");
		}

		private void waitForFileCreated(string filePath)
		{
			TimeBudget budget = TimeBudget.Start(WAIT_TIMEOUT_MS);

			WaitForFileCreated(filePath, budget, PollingWaiter.Default);
		}

		internal static void WaitForFileCreated(string filePath, TimeBudget budget, PollingWaiter waiter)
		{
			if (waiter.Wait(
				() => File.Exists(filePath),
				budget,
				WAIT_INTERVAL_MS))
			{
				return;
			}

			throw new InvalidOperationException($"Saved file was not created within {WAIT_TIMEOUT_MS} ms: {filePath}");
		}

		private Window getSaveDialog(GuiSession session)
		{
			Window mainWindow = mGuiOperator.GetMainWindow(session);

			return mProcessWindowWaiter.WaitForProcessWindow(session, mainWindow, element => isSaveDialog(element), AutomationIds.SaveDataSaveDialog.ID);
		}

		private Window getLoadDialog(GuiSession session)
		{
			var stopwatch = Stopwatch.StartNew();

			long getMainWindowMs = 0;
			long waitForProcessWindowMs = 0;

			bool completed = false;

			try
			{
				long startedMs = stopwatch.ElapsedMilliseconds;
				Window mainWindow;

				try
				{
					mainWindow = mGuiOperator.GetMainWindow(session);
				}
				finally
				{
					getMainWindowMs += stopwatch.ElapsedMilliseconds - startedMs;
				}

				startedMs = stopwatch.ElapsedMilliseconds;
				Window loadDialog;

				try
				{
					loadDialog = mProcessWindowWaiter.WaitForProcessWindow(session, mainWindow, element => isLoadDialog(element), AutomationIds.SaveDataLoadDialog.ID);
				}
				finally
				{
					waitForProcessWindowMs += stopwatch.ElapsedMilliseconds - startedMs;
				}

				completed = true;

				return loadDialog;
			}
			finally
			{
				stopwatch.Stop();

				try
				{
					mLogger.Write(
						$"[Timing] SaveDataOperator.GetLoadDialog " +
						$"Result={(completed ? "PASS" : "FAIL")} " +
						$"TotalMs={stopwatch.ElapsedMilliseconds} " +
						$"GetMainWindowMs={getMainWindowMs} " +
						$"WaitForProcessWindowMs={waitForProcessWindowMs}");
				}
				catch
				{
					// 計測ログの出力失敗でシナリオの実行結果を変更しない。
				}
			}
		}

		private bool isSaveDialog(AutomationElement element)
		{
			return element.Properties.AutomationId.ValueOrDefault == AutomationIds.SaveDataSaveDialog.ID;
		}

		private bool isLoadDialog(AutomationElement element)
		{
			return element.Properties.AutomationId.ValueOrDefault == AutomationIds.SaveDataLoadDialog.ID;
		}

		private void validateContext(ScenarioExecutionContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (context.GuiSession == null)
			{
				throw new InvalidOperationException("Gui.exe is not running.");
			}
		}

		private void validateLoadFilePath(string filePath)
		{
			if (string.IsNullOrWhiteSpace(filePath))
			{
				throw new ArgumentException("SaveData file path is empty.", nameof(filePath));
			}

			if (!File.Exists(filePath))
			{
				throw new FileNotFoundException("SaveData file was not found.", filePath);
			}
		}

		private void validateSavedFilePath(string filePath, string saveDataName)
		{
			if (string.IsNullOrWhiteSpace(filePath))
			{
				throw new InvalidOperationException($"Saved {saveDataName} file is not defined.");
			}

			if (!File.Exists(filePath))
			{
				throw new FileNotFoundException($"Saved {saveDataName} file was not found.", filePath);
			}
		}

		private IReadOnlyList<string> getExpectedSaveTypes(string level)
		{
			switch (level)
			{
				case "MITAMA":
					return new[]
					{
						MITAMA_SAVE_TYPE
					};
				case "BUILD":
					return new[]
					{
						MITAMA_SAVE_TYPE,
						BUILD_SAVE_TYPE
					};
				case "SNAPSHOT":
					return new[]
					{
						MITAMA_SAVE_TYPE,
						BUILD_SAVE_TYPE,
						SNAPSHOT_SAVE_TYPE
					};
				default:
					throw new InvalidOperationException($"Unknown SaveData level: {level}");
			}
		}

		private void waitForLoadCompleted(AutomationElement mainLoadButton)
		{
			TimeBudget budget = TimeBudget.Start(WAIT_TIMEOUT_MS);

			WaitForLoadCompleted(
				() => mainLoadButton.Properties.IsEnabled.ValueOrDefault,
				budget,
				PollingWaiter.Default);
		}

		internal static void WaitForLoadCompleted(Func<bool> isEnabled, TimeBudget budget, PollingWaiter waiter)
		{
			int stableEnabledCount = 0;
			bool disabledObserved = false;

			bool completed = waiter.Wait(() =>
			{
				bool enabled = isEnabled();

				if (!enabled)
				{
					disabledObserved = true;
					stableEnabledCount = 0;

					return false;
				}
				else if (disabledObserved)
				{
					return true;
				}
				else
				{
					stableEnabledCount++;

					return stableEnabledCount >= 2;
				}
			}, budget, WAIT_INTERVAL_MS);

			if (!completed)
			{
				throw new InvalidOperationException($"Load operation did not complete within {WAIT_TIMEOUT_MS} ms.");
			}
		}

		private static void addLoadStageTiming(List<string> timings, Stopwatch stopwatch, ref long previousElapsedMs, string stage)
		{
			long elapsedMs = stopwatch.ElapsedMilliseconds;

			timings.Add($"{stage}Ms={elapsedMs - previousElapsedMs}");

			previousElapsedMs = elapsedMs;
		}
	}
}
