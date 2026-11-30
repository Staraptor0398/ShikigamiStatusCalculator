using SaveData.Definition;
using SaveData.Serialization;
using System;
using System.Collections.Generic;

namespace SaveData.Migration
{
	public static class SaveDataMigrator
	{
		public static string Migrate(string json, SaveDataVersion targetVersion, int sourceVersion)
		{
			if (json == null)
			{
				return null;
			}


			if (targetVersion == null)
			{
				throw new ArgumentNullException(nameof(targetVersion));
			}

			if (sourceVersion > targetVersion.Version)
			{
				throw new NotSupportedException($"Downgrade migration is not supported: {sourceVersion} -> {targetVersion.Version}");
			}

			Dictionary<string, object> root = JsonParser.Parse(json) as Dictionary<string, object>;
			if (root == null)
			{
				throw new FormatException("Save data root must be an object.");
			}

			int version = sourceVersion;
			while (version < targetVersion.Version)
			{
				switch (version)
				{
					case 1:
						switch (targetVersion.Type)
						{
							case SaveDataType.MitamaSet:
								migrateMitamaSet(root);
								break;
							case SaveDataType.Build:
							case SaveDataType.CalculationSnapshot:
								migrateMitamaSet(root.TryGetValue("MitamaSet", out object data)
									? data as Dictionary<string, object> : null);
								break;
							default:
								throw new NotSupportedException($"Unsupported save data type: {targetVersion.Type}");
						}
						root = new Dictionary<string, object> { ["Version"] = 2, ["Data"] = root };
						version = 2;
						break;
					case 2:
						migrateSetEffectMode(root, targetVersion.Type);
						root["Version"] = 3;
						version = 3;
						break;
					default:
						throw new NotSupportedException($"Unsupported save data version: {version}");
				}
			}
			return JsonMigrationWriter.Write(root);
		}

		private static void migrateSetEffectMode(Dictionary<string, object> root, SaveDataType type)
		{
			if (!root.TryGetValue("Data", out object dataValue) || !(dataValue is Dictionary<string, object> data))
			{
				throw new FormatException("Save data Data must be an object.");
			}

			Dictionary<string, object> mitamaSet;
			if (type == SaveDataType.MitamaSet)
			{
				mitamaSet = data;
			}
			else if (type == SaveDataType.Build || type == SaveDataType.CalculationSnapshot)
			{
				if (!data.TryGetValue("MitamaSet", out object mitamaSetValue) ||
					!(mitamaSetValue is Dictionary<string, object> nestedMitamaSet))
				{
					throw new FormatException("Save data MitamaSet must be an object.");
				}

				mitamaSet = nestedMitamaSet;
			}
			else
			{
				throw new NotSupportedException($"Unsupported save data type: {type}");
			}

			mitamaSet["SetEffectMode"] = "TwoSet";
		}

		private static void migrateMitamaSet(Dictionary<string, object> set)
		{
			if (set == null)
			{
				return;
			}
			migrateEffects(set.TryGetValue("SetEffects", out object effects) ? effects as List<object> : null);
			migrateEffects(set.TryGetValue("UniqueEffects", out object unique) ? unique as List<object> : null);
		}

		private static void migrateEffects(List<object> effects)
		{
			if (effects == null)
			{
				return;
			}

			foreach (object item in effects)
			{
				Dictionary<string, object> effect = item as Dictionary<string, object>;
				if (effect == null) continue;
				effect.TryGetValue("Type", out object type);
				effect.TryGetValue("Value", out object value);
				effect.Remove("Type");
				effect.Remove("Value");
				effect["Stat"] = new Dictionary<string, object> { ["Type"] = type, ["Value"] = value };
			}
		}
	}
}
