using System;

namespace KutiDock.Core;

public sealed record GeminiLimit(double? Percent, DateTime? ResetsAt, string ResetText);
