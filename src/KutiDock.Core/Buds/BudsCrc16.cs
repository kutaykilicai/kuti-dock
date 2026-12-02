namespace KutiDock.Core.Buds;

/// <summary>
/// Tablo tabanlı CRC-16/XMODEM (CCITT): polinom 0x1021, başlangıç 0x0000, yansıtma yok, son XOR yok.
/// Kontrol değeri: "123456789" -> 0x31C3.
/// </summary>
public static class BudsCrc16
{
    const ushort Polynomial = 0x1021;
    static readonly ushort[] Table = BuildTable();

    static ushort[] BuildTable()
    {
        var t = new ushort[256];
        for (int i = 0; i < 256; i++)
        {
            ushort crc = (ushort)(i << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ Polynomial) : (ushort)(crc << 1);
            t[i] = crc;
        }
        return t;
    }

    public static ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = 0x0000;
        for (int i = 0; i < data.Length; i++)
            crc = (ushort)((crc << 8) ^ Table[((crc >> 8) ^ data[i]) & 0xFF]);
        return crc;
    }
}
