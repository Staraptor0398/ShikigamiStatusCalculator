using Gui.Model;
using SaveData.Model;
using System;
using System.Linq;

namespace Gui.Converter
{
	public static class MitamaSetConverter
	{
		public static MitamaSetSaveData ToSaveData(MitamaSetDto dto)
		{
			if (dto == null)
			{
				return null;
			}

			return new MitamaSetSaveData
			{
				Mitamas = dto.Mitamas.Select((mitama, index) => MitamaConverter.ToSaveData(index + 1, mitama)).ToList(),
				SetEffects = dto.SetEffects.Select(SetEffectConverter.ToSaveData).ToList(),
				UniqueEffects = dto.UniqueEffects.Select(SetEffectConverter.ToSaveData).ToList()
			};
		}

		public static MitamaSetSaveData ToSaveData(MitamaSetInputModel inputModel)
		{
			if (inputModel == null)
			{
				return null;
			}

			return new MitamaSetSaveData
			{
				SetEffectMode = getSetEffectModeText(inputModel.SetEffectMode),
				Mitamas = inputModel.Mitamas.Select((mitama, index) => MitamaConverter.ToSaveData(index + 1, mitama)).ToList(),
				SetEffects = inputModel.SetEffects.Select(SetEffectConverter.ToSaveData).ToList(),
				UniqueEffects = inputModel.UniqueEffects.Select(SetEffectConverter.ToSaveData).ToList()
			};
		}

		public static MitamaSetDto ToDto(MitamaSetInputModel inputModel)
		{
			if (inputModel == null)
			{
				return null;
			}

			return new MitamaSetDto
			{
				Mitamas = inputModel.Mitamas.Select(MitamaConverter.ToDto).ToList(),
				SetEffects = inputModel.SetEffects.Select(SetEffectConverter.ToDto).ToList(),
				UniqueEffects = inputModel.UniqueEffects.Select(SetEffectConverter.ToDto).ToList()
			};
		}

		public static MitamaSetInputModel ToInputModel(MitamaSetSaveData saveData)
		{
			if (saveData == null)
			{
				return null;
			}

			return new MitamaSetInputModel
			{
				SetEffectMode = getSetEffectMode(saveData.SetEffectMode),
				Mitamas = saveData.Mitamas.Select(MitamaConverter.ToInputModel).ToList(),
				SetEffects = saveData.SetEffects.Select(SetEffectConverter.ToInputModel).ToList(),
				UniqueEffects = saveData.UniqueEffects.Select(SetEffectConverter.ToInputModel).ToList()
			};
		}

		private static string getSetEffectModeText(SetEffectMode mode)
		{
			switch (mode)
			{
				case SetEffectMode.TwoSet:
					return "TwoSet";
				case SetEffectMode.SixSet:
					return "SixSet";
				default:
					throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported SetEffectMode.");
			}
		}

		private static SetEffectMode getSetEffectMode(string mode)
		{
			switch (mode)
			{
				case "TwoSet":
					return SetEffectMode.TwoSet;
				case "SixSet":
					return SetEffectMode.SixSet;
				default:
					throw new FormatException($"Unsupported SetEffectMode: {mode}");
			}
		}
	}
}
