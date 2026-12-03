using System.Runtime.CompilerServices;

namespace KutiDock.Core;

public sealed record MenuBarWindowActionItem(string Text, MenuBarWindowActionKind Kind, string? Arg = null, string? Shortcut = null, bool IsDestructive = false)
{
	public bool IsSeparator => Kind == MenuBarWindowActionKind.Separator;

	public static readonly MenuBarWindowActionItem SeparatorItem = new MenuBarWindowActionItem("-", MenuBarWindowActionKind.Separator);

	[CompilerGenerated]
	private MenuBarWindowActionItem(MenuBarWindowActionItem original)
	{
		Text = original.Text;
		Kind = original.Kind;
		Arg = original.Arg;
		Shortcut = original.Shortcut;
		IsDestructive = original.IsDestructive;
	}
}
