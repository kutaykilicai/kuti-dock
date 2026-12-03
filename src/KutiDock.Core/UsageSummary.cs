using System;

namespace KutiDock.Core;

public sealed record UsageSummary(string? Membership, double? TotalPercent, double? AutoPercent, double? ApiPercent, double? UsedDollars, double? LimitDollars, bool OnDemandEnabled, double? OnDemandUsedDollars, double? OnDemandLimitDollars, DateTimeOffset? CycleEnd);
