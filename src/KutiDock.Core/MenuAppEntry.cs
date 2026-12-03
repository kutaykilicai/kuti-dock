namespace KutiDock.Core;

public sealed record MenuAppEntry(string Name, string Target, string? Arguments = null, bool Pinned = true, bool Running = false);
