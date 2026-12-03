using System.Runtime.CompilerServices;

namespace KutiDock.Core;

public sealed record MenuEntry(string Text, MenuCommand Command = MenuCommand.None, string? Arg = null, string? Shortcut = null)
{
	public bool IsSeparator => Text == "-";

	public static readonly MenuEntry Separator = new MenuEntry("-");

	public static MenuEntry Key(string text, string keys)
	{
		return new MenuEntry(text, MenuCommand.Keys, keys, keys);
	}

	[CompilerGenerated]
	private MenuEntry(MenuEntry original)
	{
		Text = original.Text;
		Command = original.Command;
		Arg = original.Arg;
		Shortcut = original.Shortcut;
	}
}
