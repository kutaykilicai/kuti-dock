using System;

namespace KutiDock.Core;

public sealed record AiBalance(AiProvider Provider, double? Value, DateTimeOffset? UpdatedAt, string Note);
