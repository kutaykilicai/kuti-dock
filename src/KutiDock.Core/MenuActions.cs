using System;

namespace KutiDock.Core;

public static class MenuActions
{
	public const uint WmCut = 768u;

	public const uint WmCopy = 769u;

	public const uint WmPaste = 770u;

	public const uint WmUndo = 772u;

	public const uint EmSetSel = 177u;

	public const int ActivateWaitMs = 600;

	public const int ActivatePollMs = 20;

	public const int ModifierGapMs = 12;

	public static uint EditMessage(string? shortcut)
	{
		return (shortcut ?? "").Replace(" ", "").ToUpperInvariant() switch
		{
			"CTRL+X" => 768u, 
			"CTRL+C" => 769u, 
			"CTRL+V" => 770u, 
			"CTRL+Z" => 772u, 
			"CTRL+A" => 177u, 
			_ => 0u, 
		};
	}

	public static bool UnderstandsEditMessages(string? className)
	{
		if (string.IsNullOrEmpty(className))
		{
			return false;
		}
		if (!className.Equals("Edit", StringComparison.OrdinalIgnoreCase) && !className.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase) && !className.StartsWith("RICHEDIT", StringComparison.OrdinalIgnoreCase) && !className.StartsWith("Scintilla", StringComparison.OrdinalIgnoreCase))
		{
			if (className.StartsWith("TextBox", StringComparison.OrdinalIgnoreCase))
			{
				return className.Contains("Edit", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	public static bool ReadyToSend(bool targetIsForeground, int waitedMs)
	{
		if (!targetIsForeground)
		{
			return waitedMs >= 600;
		}
		return true;
	}
}
