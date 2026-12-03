namespace KutiDock.Core;

public sealed record EverythingIniSettings(string SortRaw, bool SortAscending, bool MatchPath, bool MatchCase, bool MatchWholeWord, bool MatchDiacritics, uint SortIpcCode)
{
	public uint SearchFlags => (MatchCase ? 1u : 0u) | (uint)(MatchWholeWord ? 2 : 0) | (uint)(MatchPath ? 4 : 0) | (uint)(MatchDiacritics ? 16 : 0);

	public static EverythingIniSettings Default => new EverythingIniSettings("Name", SortAscending: true, MatchPath: false, MatchCase: false, MatchWholeWord: false, MatchDiacritics: false, 1u);
}
