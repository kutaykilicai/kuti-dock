namespace KutiDock.Core.Buds;

/// <summary>
/// Galaxy Buds RFCOMM protokolü sabitleri ve mesaj kimlikleri.
/// Tüm kimlikler ve çerçeve baytları gerçek cihazda (Galaxy Buds3 Pro) doğrulanmalıdır; tek yerde tutulur.
/// </summary>
public static class BudsMsg
{
    public const byte SOM = 0xFD;
    public const byte EOM = 0xDD;

    public const ushort SizeMask = 0x03FF;
    public const ushort FlagRequestResponse = 0x1000;
    public const ushort FlagFragment = 0x2000;
    public const int MaxFrameSize = 1023;
    public const int MinFrameSize = 3; // msgId (1) + CRC (2)

    // Gerçek cihazda doğrulanmalı (doğrulanacak):
    public const byte STATUS_UPDATED = 0x60;
    public const byte EXTENDED_STATUS_UPDATED = 0x61;
    public const byte NOISE_CONTROLS_UPDATE = 0x77; // kulaklık -> PC
    public const byte SET_NOISE_CONTROLS = 0x78;    // PC -> kulaklık
    public const byte FIND_MY_EARBUDS_START = 0xA0;
    public const byte FIND_MY_EARBUDS_STOP = 0xA1;
}

/// <summary>Aktif ses/gürültü denetim kipleri (gerçek cihazda doğrulanmalı).</summary>
public enum BudsNoiseMode : byte
{
    Off = 0,
    Anc = 1,
    Ambient = 2,
    Adaptive = 3,
}

/// <summary>Kulaklık yerleşim durumu (placement nibble).</summary>
public enum BudsPlacement : byte
{
    Unknown = 0,
    Wearing = 1,
    NotWearing = 2,
    InCase = 3,
    InClosedCase = 4,
}

/// <summary>SPP denetim kanalı bağlantı durumu.</summary>
public enum BudsSppState
{
    Disconnected = 0,
    Connecting = 1,
    Connected = 2,
    OfficialAppConnected = 3,
    ControlUnavailable = 4,
}

/// <summary>Çözülmüş tek protokol çerçevesi.</summary>
public sealed record BudsFrame(byte MsgId, byte[] Payload, bool IsFragment, bool Flag1000);

/// <summary>Kulaklık ve kutu durumu (bilinmeyen alanlar null).</summary>
public sealed record BudsStatus(
    int? BatteryLeft,
    int? BatteryRight,
    int? BatteryCase,
    BudsPlacement PlacementLeft,
    BudsPlacement PlacementRight,
    BudsNoiseMode? NoiseMode)
{
    public static readonly BudsStatus Empty = new(null, null, null, BudsPlacement.Unknown, BudsPlacement.Unknown, null);
}
