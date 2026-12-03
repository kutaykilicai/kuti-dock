namespace KutiDock.Core;

public sealed record CalcResult(bool Ok, double Value, string Formatted, string? Error = null);
