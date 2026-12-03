using System;

namespace KutiDock.Core;

public sealed class ManualLimit
{
	public double? Percent { get; set; }

	public DateTimeOffset? ResetsAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }
}
