namespace KutiDock.Core.Buds;

/// <summary>
/// Ses bağlantısını kesme/kurma politika yardımcıları (platformdan bağımsız, birim test edilir).
/// Kasa'da IPart.Activate(IKsControl) 0x80004002 (E_NOINTERFACE) döndüğü görüldü; bu durumda
/// süzgeç topolojisi ve radyo ACL koparması denenir.
/// </summary>
public static class BudsAudioPolicy
{
    public const int ENoInterface = unchecked((int)0x80004002);
    public const int ENotImpl = unchecked((int)0x80004001);
    public const int EFail = unchecked((int)0x80004005);

    public static bool IsNoInterface(int hr) => hr == ENoInterface;

    /// <summary>IKsControl doğrudan alınamazsa süzgeç topolojisinde (subunit) aramaya değer mi?</summary>
    public static bool ShouldTryFilterTopology(int activateHr) =>
        activateHr == ENoInterface || activateHr == ENotImpl || activateHr == EFail || activateHr != 0;

    /// <summary>KS denemesi bittikten sonra aygıt hâlâ bağlıysa radyo ACL koparması kullanılır.</summary>
    public static bool ShouldRadioDisconnect(bool anyKsSuccess, bool stillConnectedAfterWait) =>
        stillConnectedAfterWait;

    /// <summary>IOCTL_BTH_DISCONNECT_DEVICE için 8 bayt little-endian adres (6 bayt + 2 sıfır).</summary>
    public static byte[] AddressToRadioBuffer(ulong address)
    {
        var buf = new byte[8];
        for (int i = 0; i < 8; i++)
            buf[i] = (byte)((address >> (8 * i)) & 0xFF);
        return buf;
    }

    public static ulong AddressFromRadioBuffer(byte[] buf)
    {
        if (buf == null || buf.Length < 6) return 0;
        ulong v = 0;
        int n = Math.Min(8, buf.Length);
        for (int i = 0; i < n; i++)
            v |= (ulong)buf[i] << (8 * i);
        return v & 0xFFFFFFFFFFFFUL;
    }

    /// <summary>
    /// IPart.GetGlobalId değerinden KS süzgeç aygıt yolunu çıkarır.
    /// Örnek: {2}.\\?\bthenum#...#{6994ad04-...}\src/00010001 → \\?\bthenum#...#{6994ad04-...}
    /// </summary>
    public static string? FilterPathFromGlobalId(string? globalId)
    {
        if (string.IsNullOrWhiteSpace(globalId)) return null;
        var s = globalId.Trim();
        int unc = s.IndexOf(@"\\?\", StringComparison.Ordinal);
        if (unc < 0) unc = s.IndexOf(@"\\.\", StringComparison.Ordinal);
        if (unc < 0) return null;
        s = s[unc..];

        // Pin / düğüm soneki: \src\...  /src/...  \wave\...  /wave/...
        int cut = IndexOfPinSuffix(s);
        if (cut > 0) s = s[..cut];

        s = s.TrimEnd('\\', '/');
        return s.Length >= 8 ? s : null;
    }

    static int IndexOfPinSuffix(string s)
    {
        int best = -1;
        foreach (var token in new[] { @"\src\", "/src/", @"\src/", "/src\\", @"\wave\", "/wave/", @"\wave/", "/wave\\" })
        {
            int i = s.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (i >= 0 && (best < 0 || i < best)) best = i;
        }
        return best;
    }
}
