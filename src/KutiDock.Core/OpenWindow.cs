namespace KutiDock.Core;

public sealed record OpenWindow(long Handle, string AppKey, string AppName, string Title, bool Minimized, bool Foreground);
