using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace KutiDock.Core;

public sealed record FitPlan(double Scale, bool Compact, IReadOnlyList<string> Hidden)
{
	public static readonly FitPlan Natural = new FitPlan(1.0, Compact: false, Array.Empty<string>());

	public bool SameAs(FitPlan o)
	{
		if (Compact == o.Compact && Hidden.SequenceEqual(o.Hidden))
		{
			return Math.Abs(Scale - o.Scale) < 0.01;
		}
		return false;
	}

	[CompilerGenerated]
	private FitPlan(FitPlan original)
	{
		Scale = original.Scale;
		Compact = original.Compact;
		Hidden = original.Hidden;
	}
}
