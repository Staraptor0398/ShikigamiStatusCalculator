using Gui.Definition;

namespace Gui.Resolver
{
	public static class MitamaEffectValueResolver
	{
		public static double ResolveSetEffect(string text)
		{
			if (MitamaEffectValueDefinition.TryGetSetEffectValue(text, out double value))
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
