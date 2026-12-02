namespace KutiDock.Core.Buds;

/// <summary>
/// SPP denetim kanalı bağlantı hatası sınıflandırması ve yeniden deneme gecikmeleri.
/// Resmi Samsung Galaxy Buds uygulaması açıkken ikinci RFCOMM bağlantısı reddedilir veya hemen kapanır;
/// bu durumda hata göstermek yerine bilgilendirici "Resmi uygulama bağlı" durumuna geçilir.
/// </summary>
public static class BudsLinkPolicy
{
    public const int ImmediateRemoteClose = 0;
    public const int WsaEacces = 10013;
    public const int WsaEaddrInUse = 10048;
    public const int WsaEconnAborted = 10053;
    public const int WsaEconnReset = 10054;
    public const int WsaEtimedOut = 10060;
    public const int WsaEconnRefused = 10061;

    static readonly string[] OfficialAppTokens = ["GalaxyBudsClient", "GalaxyBuds", "Galaxy Buds"];

    public static bool IsOfficialAppProcessName(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return false;
        foreach (var token in OfficialAppTokens)
            if (processName.Contains(token, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public static BudsSppState Classify(int wsaError, bool officialAppRunning)
    {
        if (officialAppRunning && IsContentionError(wsaError))
            return BudsSppState.OfficialAppConnected;
        return BudsSppState.ControlUnavailable;
    }

    static bool IsContentionError(int wsaError) => wsaError is
        ImmediateRemoteClose or
        WsaEacces or
        WsaEaddrInUse or
        WsaEconnAborted or
        WsaEconnReset or
        WsaEtimedOut or
        WsaEconnRefused;

    public static TimeSpan RetryDelay(BudsSppState state, int consecutiveFailures)
    {
        if (state == BudsSppState.OfficialAppConnected)
            return TimeSpan.FromSeconds(30);

        int clamped = Math.Clamp(consecutiveFailures, 0, 3);
        int seconds = 5 << clamped; // 5, 10, 20, 40 sn
        return TimeSpan.FromSeconds(Math.Min(seconds, 30));
    }
}
