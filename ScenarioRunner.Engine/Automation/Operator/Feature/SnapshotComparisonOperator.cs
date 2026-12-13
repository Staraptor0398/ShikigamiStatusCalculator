using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using ScenarioRunner.Automation.Definition;
using ScenarioRunner.Automation.Waiter;
using ScenarioRunner.Execution;
using ScenarioRunner.Log;
using ScenarioRunner.Waiting;
using System;
using System.Collections.Generic;
using System.IO;

namespace ScenarioRunner.Automation.Operator.Feature
{
	public class SnapshotComparisonOperator
	{
		private const int WAIT_TIMEOUT_MS = 5000;
		private const int WAIT_INTERVAL_MS = 100;

		private readonly GuiOperator mGuiOperator;
		private readonly ButtonOperator mButtonOperator;
		private readonly FileDialogOperator mFileDialogOperator;
		private readonly DataGridViewOperator mDataGridViewOperator;

		private readonly ProcessWindowWaiter mProcessWindowWaiter;
		private readonly FileDialogWaiter mFileDialogWaiter;

		private Window mResultForm;

		private IReadOnlyDictionary<string, string[]> mComparisonResultRows;

		public SnapshotComparisonOperator(ScenarioLogger logger)
		{
			if (logger == null)
			{
				throw new ArgumentNullException(nameof(logger));
			}

			mGuiOperator = new GuiOperator();
			mButtonOperator = new ButtonOperator();
			mFileDialogOperator = new FileDialogOperator();
			mDataGridViewOperator = new DataGridViewOperator();

			mProcessWindowWaiter = new ProcessWindowWaiter();
			mFileDialogWaiter = new FileDialogWaiter(logger);
		}

		public void Compare(ScenarioExecutionContext context, string baseSnapshotPath, string targetSnapshotPath)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (string.IsNullOrWhiteSpace(baseSnapshotPath))
			{
				throw new ArgumentException("Base snapshot path is empty.", nameof(baseSnapshotPath));
			}

			if (string.IsNullOrWhiteSpace(targetSnapshotPath))
			{
				throw new ArgumentException("Target snapshot path is empty.", nameof(targetSnapshotPath));
			}

			mResultForm = null;
			mComparisonResultRows = null;

			GuiSession session = context.GuiSession;

			string stage = "OpenCompareDialog";

			try
			{
				AutomationElement compareSnapshotButton = mGuiOperator.GetMainElement(session, AutomationIds.MainForm.COMPARE_SNAPSHOT, ControlType.Button);

				mButtonOperator.PostClick(compareSnapshotButton);

				Window mainWindow = mGuiOperator.GetMainWindow(session);

				Window fileSelectDialog = mProcessWindowWaiter.WaitForProcessWindow(session, mainWindow, element => element.AutomationId == AutomationIds.SnapshotCompareFileSelectDialog.ID, AutomationIds.SnapshotCompareFileSelectDialog.ID);

				stage = "GetCompareControls";

				var elementMap = new AutomationElementMap(fileSelectDialog.FindAllChildren());

				AutomationElement browseBaseSnapshotButton = elementMap.Get(AutomationIds.SnapshotCompareFileSelectDialog.BROWSE_BASE_SNAPSHOT, ControlType.Button);
				AutomationElement browseTargetSnapshotButton = elementMap.Get(AutomationIds.SnapshotCompareFileSelectDialog.BROWSE_TARGET_SNAPSHOT, ControlType.Button);
				AutomationElement compareButton = elementMap.Get(AutomationIds.SnapshotCompareFileSelectDialog.COMPARE, ControlType.Button);

				stage = "SelectBaseSnapshot";

				mButtonOperator.PostClick(browseBaseSnapshotButton);

				FileDialogElements baseFileDialogElements = mFileDialogWaiter.WaitForFileDialog(session, fileSelectDialog);

				mFileDialogOperator.SelectLoadFile(baseFileDialogElements, context.ResolvePath(baseSnapshotPath));

				stage = "SelectTargetSnapshot";

				mButtonOperator.PostClick(browseTargetSnapshotButton);

				FileDialogElements targetFileDialogElements = mFileDialogWaiter.WaitForFileDialog(session, fileSelectDialog);

				mFileDialogOperator.SelectLoadFile(targetFileDialogElements, context.ResolvePath(targetSnapshotPath));

				stage = "ExecuteComparison";

				waitForEnabled(compareButton);

				mButtonOperator.PostClick(compareButton);

				stage = "WaitForResult";

				mResultForm = mProcessWindowWaiter.WaitForProcessWindow(session, mainWindow, element => element.AutomationId == AutomationIds.StatusComparisonResultForm.ID, AutomationIds.StatusComparisonResultForm.ID);
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException($"SnapshotComparisonOperator.Compare failed at stage '{stage}': " + $"{ex.Message}", ex);
			}
		}

		public void CompareSaved(ScenarioExecutionContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (string.IsNullOrWhiteSpace(context.SavedSnapshotBaseFilePath))
			{
				throw new InvalidOperationException("Saved BASE snapshot is not defined.");
			}

			if (string.IsNullOrWhiteSpace(context.SavedSnapshotTargetFilePath))
			{
				throw new InvalidOperationException("Saved TARGET snapshot is not defined.");
			}

			if (!File.Exists(context.SavedSnapshotBaseFilePath))
			{
				throw new FileNotFoundException("Saved BASE snapshot was not found.", context.SavedSnapshotBaseFilePath);
			}

			if (!File.Exists(context.SavedSnapshotTargetFilePath))
			{
				throw new FileNotFoundException("Saved TARGET snapshot was not found.", context.SavedSnapshotTargetFilePath);
			}

			Compare(context, context.SavedSnapshotBaseFilePath, context.SavedSnapshotTargetFilePath);
		}

		public void Check(GuiSession session, string statusName, string expectedDifference)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (mResultForm == null || !mResultForm.IsAvailable)
			{
				throw new InvalidOperationException("Snapshot comparison result window is not available.");
			}

			if (mComparisonResultRows == null)
			{
				mComparisonResultRows = mDataGridViewOperator.GetRowValues(mResultForm, AutomationIds.StatusComparisonResultForm.COMPARISON_RESULT);
			}

			string actualDifference = mDataGridViewOperator.GetCellValue(mComparisonResultRows, statusName, 1);

			if (actualDifference != expectedDifference)
			{
				throw new InvalidOperationException($"Snapshot comparison mismatch. " + $"Status: {statusName}, " + $"Expected={expectedDifference}, " + $"Actual: {actualDifference}");
			}
		}

		private void waitForEnabled(AutomationElement element)
		{
			TimeBudget budget = TimeBudget.Start(WAIT_TIMEOUT_MS);

			WaitForEnabled(
				() => element.Properties.IsEnabled.ValueOrDefault,
				budget,
				PollingWaiter.Default);
		}

		internal static void WaitForEnabled(Func<bool> isEnabled, TimeBudget budget, PollingWaiter waiter)
		{
			if (waiter.Wait(isEnabled, budget, WAIT_INTERVAL_MS))
			{
				return;
			}

			throw new InvalidOperationException($"Element was not enabled within {WAIT_TIMEOUT_MS} ms.");
		}
	}
}
