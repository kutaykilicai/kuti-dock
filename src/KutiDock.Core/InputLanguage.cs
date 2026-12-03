using System.Globalization;

namespace KutiDock.Core;

public static class InputLanguage
{
	public static string Short(int langId)
	{
		int culture = langId & 0xFFFF;
		try
		{
			return new CultureInfo(culture).TwoLetterISOLanguageName.ToUpperInvariant();
		}
		catch (CultureNotFoundException)
		{
			return "??";
		}
	}
}
