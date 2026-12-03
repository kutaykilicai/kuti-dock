namespace KutiDock.Core;

public sealed record PaletteItem(PaletteItemKind Kind, string GroupTitle, string Title, string Subtitle, string Target, string? CopyText = null, long WindowHandle = 0L, bool IsFile = false, bool Selectable = true);
