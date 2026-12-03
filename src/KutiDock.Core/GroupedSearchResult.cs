using System.Collections.Generic;

namespace KutiDock.Core;

public sealed record GroupedSearchResult(QuickHit? BestMatch, IReadOnlyList<QuickHit> Apps, IReadOnlyList<QuickHit> Settings, IReadOnlyList<QuickHit> Documents)
{
	public IEnumerable<QuickHit> AllHits()
	{
		if ((object)BestMatch != null)
		{
			yield return BestMatch;
		}
		foreach (QuickHit app in Apps)
		{
			yield return app;
		}
		foreach (QuickHit setting in Settings)
		{
			yield return setting;
		}
		foreach (QuickHit document in Documents)
		{
			yield return document;
		}
	}
}
