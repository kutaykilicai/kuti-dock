namespace KutiDock.Core.Buds;

/// <summary>Çerçevelerden kulaklık durumunu (pil, yerleşim, gürültü denetimi) güvenli biçimde günceller.</summary>
public static class BudsStatusParser
{
    public static BudsStatus Apply(BudsStatus current, BudsFrame frame)
    {
        if (frame.IsFragment)
            return current;

        return frame.MsgId switch
        {
            BudsMsg.STATUS_UPDATED => ParseStatusPayload(current, frame.Payload, offset: 0),
            BudsMsg.EXTENDED_STATUS_UPDATED => ParseStatusPayload(current, frame.Payload, offset: 1),
            BudsMsg.NOISE_CONTROLS_UPDATE => ParseNoiseControl(current, frame.Payload),
            _ => current,
        };
    }

    static BudsStatus ParseStatusPayload(BudsStatus current, byte[] payload, int offset)
    {
        // STATUS_UPDATED:          [0] rev, [1] batL, [2] batR, [3] coupled, [4] main, [5] placement, [6] batCase
        // EXTENDED_STATUS_UPDATED: [0] rev, [1] earType, [2] batL, [3] batR, [4] coupled, [5] main, [6] placement, [7] batCase
        int idxBatL = 1 + offset;
        int idxBatR = 2 + offset;
        int idxPlacement = 5 + offset;
        int idxBatCase = 6 + offset;

        BudsPlacement pL = current.PlacementLeft;
        BudsPlacement pR = current.PlacementRight;
        if (payload.Length > idxPlacement)
        {
            byte pl = payload[idxPlacement];
            pL = DecodePlacement((pl >> 4) & 0x0F);
            pR = DecodePlacement(pl & 0x0F);
        }

        int? batL = payload.Length > idxBatL ? DecodeBudBattery(payload[idxBatL], pL) : current.BatteryLeft;
        int? batR = payload.Length > idxBatR ? DecodeBudBattery(payload[idxBatR], pR) : current.BatteryRight;
        int? batCase = payload.Length > idxBatCase ? DecodeCaseBattery(payload[idxBatCase]) : current.BatteryCase;

        return current with
        {
            BatteryLeft = batL,
            BatteryRight = batR,
            BatteryCase = batCase,
            PlacementLeft = pL,
            PlacementRight = pR,
        };
    }

    static BudsStatus ParseNoiseControl(BudsStatus current, byte[] payload)
    {
        if (payload.Length < 1) return current;
        byte raw = payload[0];
        if (raw > (byte)BudsNoiseMode.Adaptive) return current;
        return current with { NoiseMode = (BudsNoiseMode)raw };
    }

    static BudsPlacement DecodePlacement(int nibble) => nibble switch
    {
        1 => BudsPlacement.Wearing,
        2 => BudsPlacement.NotWearing,
        3 => BudsPlacement.InCase,
        4 => BudsPlacement.InClosedCase,
        _ => BudsPlacement.Unknown,
    };

    static int? DecodeBudBattery(byte raw, BudsPlacement placement)
    {
        if (raw > 100) return null;
        if (raw == 0 && placement == BudsPlacement.Unknown) return null;
        return Math.Clamp((int)raw, 0, 100);
    }

    static int? DecodeCaseBattery(byte raw)
    {
        if (raw > 100) return null;
        return Math.Clamp((int)raw, 0, 100);
    }
}

/// <summary>Kulaklığa gönderilecek komut çerçeveleri.</summary>
public static class BudsCommands
{
    public static byte[] SetNoiseControl(BudsNoiseMode mode) =>
        BudsFrameCodec.Encode(BudsMsg.SET_NOISE_CONTROLS, [(byte)mode]);

    public static byte[] FindStart() =>
        BudsFrameCodec.Encode(BudsMsg.FIND_MY_EARBUDS_START);

    public static byte[] FindStop() =>
        BudsFrameCodec.Encode(BudsMsg.FIND_MY_EARBUDS_STOP);
}

/// <summary>Dock kartı ve panel için saf durum/pil metin biçimlendiricileri.</summary>
public static class BudsStatusFormat
{
    public enum BatteryTier { Unknown, Red, Orange, Green }

    public static BatteryTier GetBatteryTier(int? percent) => percent switch
    {
        null => BatteryTier.Unknown,
        <= 10 => BatteryTier.Red,
        <= 20 => BatteryTier.Orange,
        _ => BatteryTier.Green,
    };

    public static string? TileBatteryText(BudsStatus status)
    {
        if (status.BatteryLeft is { } l && status.BatteryRight is { } r) return $"L {l} · R {r}";
        if (status.BatteryLeft is { } lOnly) return $"L {lOnly}";
        if (status.BatteryRight is { } rOnly) return $"R {rOnly}";
        return null;
    }

    public static string TileStateText(bool configured, bool found, bool busyConnecting, bool audioConnected, BudsSppState sppState, BudsStatus status)
    {
        if (!configured) return "Seçilmedi";
        if (busyConnecting) return "Bağlanıyor…";
        if (!found) return "Bulunamadı";
        if (!audioConnected) return "Bağlı değil";
        if (sppState == BudsSppState.OfficialAppConnected) return "Resmi uygulama bağlı";
        return TileBatteryText(status) ?? "Bağlı";
    }

    public static string ChannelStatusText(BudsSppState sppState) => sppState switch
    {
        BudsSppState.Connected => "Bağlı",
        BudsSppState.Connecting => "Denetim kanalı bağlanıyor…",
        BudsSppState.OfficialAppConnected => "Resmi uygulama bağlı",
        _ => "Denetim kanalı yok",
    };

    public static string? PlacementHint(BudsPlacement placement) => placement switch
    {
        BudsPlacement.InCase or BudsPlacement.InClosedCase => "Kutuda",
        BudsPlacement.Wearing => "Kulakta",
        BudsPlacement.NotWearing => "Dışarıda",
        _ => null,
    };
}
