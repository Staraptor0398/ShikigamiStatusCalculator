using Gui.Definition;
using Gui.Model;

namespace Gui.Resolver
{
	public static class MitamaEffectValueResolver
	{
		public static double ResolveSetEffect(string text)
		{
			return ResolveSetEffect(text, SetEffectMode.TwoSet);
		}

		public static double ResolveSetEffect(string text, SetEffectMode mode)
		{
			if (MitamaEffectValueDefinition.TryGetSetEffectValue(text, mode, out double value))
			{
				return value;
			}

			return 0.0;
		}

		public static double ResolveUniqueEffect(string text)
		{
			if (MitamaEffectValueDefinition.TryGetUniqueEffectValue(text, out double value))
			{
				return value;
			}

			return 0.0;
		}
	}
}
