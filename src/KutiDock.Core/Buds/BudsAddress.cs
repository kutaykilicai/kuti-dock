using System.Globalization;

namespace KutiDock.Core.Buds;

/// <summary>48-bit Bluetooth adresi (ulong &lt;-&gt; "XX:XX:XX:XX:XX:XX") dönüşümü.</summary>
public static class BudsAddress
{
    public static string Format(ulong address)
    {
        if ((address >> 48) != 0)
            throw new ArgumentOutOfRangeException(nameof(address), "Bluetooth adresi 48 bit olmalıdır.");

        Span<char> chars = stackalloc char[17];
        const string hex = "0123456789ABCDEF";
        int pos = 0;
        for (int shift = 40; shift >= 0; shift -= 8)
        {
            byte b = (byte)((address >> shift) & 0xFF);
            chars[pos++] = hex[b >> 4];
            chars[pos++] = hex[b & 0xF];
            if (shift > 0) chars[pos++] = ':';
        }
        return new string(chars);
    }

    /// <summary>Ayraçsız 12 haneli büyük harf hex biçimi (PnP aygıt kimliği eşlemesi için).</summary>
    public static string FormatCompact(ulong address)
    {
        if ((address >> 48) != 0)
            throw new ArgumentOutOfRangeException(nameof(address), "Bluetooth adresi 48 bit olmalıdır.");
        return address.ToString("X12", CultureInfo.InvariantCulture);
    }

    public static bool TryParse(string? text, out ulong address)
    {
        address = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var s = text.Trim();
        if (s.Length == 17)
        {
            char sep = s[2];
            if (sep != ':' && sep != '-') return false;
            ulong val = 0;
            for (int i = 0; i < 6; i++)
            {
                int off = i * 3;
                if (i > 0 && s[off - 1] != sep) return false;
                if (!TryHexByte(s[off], s[off + 1], out byte b)) return false;
                val = (val << 8) | b;
            }
            address = val;
            return true;
        }

        if (s.Length == 12)
        {
            ulong val = 0;
            for (int i = 0; i < 6; i++)
            {
                if (!TryHexByte(s[i * 2], s[i * 2 + 1], out byte b)) return false;
                val = (val << 8) | b;
            }
            address = val;
            return true;
        }

        return false;
    }

    public static ulong Parse(string text)
    {
        if (!TryParse(text, out ulong addr))
            throw new FormatException($"Geçersiz Bluetooth adresi: '{text}'");
        return addr;
    }

    static bool TryHexByte(char hi, char lo, out byte value)
    {
        value = 0;
        int h = HexNibble(hi), l = HexNibble(lo);
        if (h < 0 || l < 0) return false;
        value = (byte)((h << 4) | l);
        return true;
    }

    static int HexNibble(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => -1,
    };
}
