namespace ScenarioRunner.Automation.Definition
{
	internal static class AutomationIds
	{
		internal static class MainForm
		{
			public const string ID = "MainForm";

			public const string SHIKIGAMI = "cmbShikigami";

			public const string RARITY_FILTER = "cmbRarityFilter";

			public const string TWO_SET_EFFECT_MODE = "rdbTwoSetEffect";
			public const string SIX_SET_EFFECT_MODE = "rdbSixSetEffect";

			public const string BASE_STATS = "txtBaseStats";

			public static string MainStat(int mitamaSlot)
			{
				return $"cmbMainStat{mitamaSlot}";
			}

			public static string MainStatValue(int mitamaSlot)
			{
				return $"txtMainVal{mitamaSlot}";
			}

			public static string SubStat(int mitamaSlot, int subSlot)
			{
				return $"cmbSubStat{subSlot}{mitamaSlot}";
			}

			public static string SubStatValue(int mitamaSlot, int subSlot)
			{
				return $"txtSubVal{subSlot}{mitamaSlot}";
			}

			public static string SetEffect(int slot)
			{
				return $"cmbSetBonus{slot}";
			}

			public static string UniqueEffect(int slot)
			{
				return $"cmbUnique{slot}";
			}

			public const string CALCULATE = "btnCalc";
			public const string CALC_DETAIL = "btnResultView";
			public const string MITAMA_ONLY = "txtMitamaOnly";
			public const string FINAL_STATS = "txtFinalStats";

			public const string SAVE = "btnSave";
			public const string LOAD = "btnLoad";
			public const string CLEAR = "btnClear";
			public const string CLEAR_SHIKIGAMI = "btnClearShikigami";
			public const string RELOAD_SHIKIGAMI = "btnReLoad";
			public const string REGISTER_SHIKIGAMI = "btnAddShikigami";
			public const string EDIT_SHIKIGAMI = "btnEditShikigami";
			public const string SHIKIGAMI_RECOVERY = "btnRecoveryShikigami";
			public const string COMPARE_SNAPSHOT = "btnCompareResult";
		}

		internal static class ResultViewForm
		{
			public const string ID = "ResultViewForm";

			public const string MITAMA_STATUS = "txtMitamaStatus";
			public const string FINAL_STATUS = "txtFinalStatus";
			public const string CLOSE = "btnClose";
		}

		internal static class SaveDataSaveDialog
		{
			public const string ID = "SaveDataSaveDialog";

			public const string SAVE_TYPE = "cmbSaveType";
			public const string FILE_PATH = "txtFilePath";
			public const string BROWSE = "btnBrowse";
			public const string SAVE = "btnSave";
			public const string CANCEL = "btnCancel";
		}

		internal static class SaveDataLoadDialog
		{
			public const string ID = "SaveDataLoadDialog";

			public const string LOAD_TYPE = "cmbLoadType";
			public const string FILE_PATH = "txtFilePath";
			public const string BROWSE = "btnBrowse";
			public const string LOAD = "btnLoad";
		}

		internal static class ShikigamiRegisterForm
		{
			public const string ID = "ShikigamiRegisterForm";

			public const string RARITY = "cmbRarity";
			public const string NAME = "txtName";

			public const string ATTACK = "txtAttack";
			public const string HP = "txtHP";
			public const string DEFENSE = "txtDefense";
			public const string SPEED = "txtSpeed";
			public const string CRIT_RATE = "txtCritRate";
			public const string CRIT_DAMAGE = "txtCritDamage";
			public const string EFFECT_HIT = "txtEffectHit";
			public const string EFFECT_RESIST = "txtEffectResist";

			public const string REGISTER = "btnRegister";
		}

		internal static class ShikigamiRecoveryDialog
		{
			public const string ID = "ShikigamiRecoveryDialog";

			public const string RECOVERY = "btnRecovery";
		}

		internal static class SnapshotCompareFileSelectDialog
		{
			public const string ID = "SnapshotCompareFileSelectDialog";

			public const string BROWSE_BASE_SNAPSHOT = "btnBrowseBaseSnapshot";
			public const string BROWSE_TARGET_SNAPSHOT = "btnBrowseTargetSnapshot";
			public const string COMPARE = "btnCompare";
		}

		internal static class StatusComparisonResultForm
		{
			public const string ID = "StatusComparisonResultForm";

			public const string COMPARISON_RESULT = "dgvComparisonResult";
		}

		internal static class MessageBox
		{
			public const string OK = "1";
			public const string CANCEL = "2";
			public const string YES = "6";
			public const string NO = "7";
		}
	}
}
