using System;

namespace KutiDock.Core;

public sealed record SandUsage(bool Enabled, double? Percent, DateTimeOffset? ResetsAt);
