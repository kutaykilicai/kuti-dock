namespace KutiDock.Core;

public readonly record struct ScanWindow(string ClassName, Box Rect, bool Maximized, bool HasCaption, bool Ignorable);
