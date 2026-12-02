using System.Runtime.InteropServices;

namespace KutiDock.Core.Buds;

/// <summary>
/// Galaxy Buds RFCOMM çerçeve kodlayıcısı.
/// Biçim: SOM(0xFD) | header(2B LE) | msgId(1B) | payload(n) | CRC16(2B LE) | EOM(0xDD).
/// </summary>
public static class BudsFrameCodec
{
    public static byte[] Encode(byte msgId, ReadOnlySpan<byte> payload)
    {
        int size = 1 + payload.Length + 2;
        if (size > BudsMsg.MaxFrameSize)
            throw new ArgumentOutOfRangeException(nameof(payload), $"Çerçeve boyutu üst sınırı ({BudsMsg.MaxFrameSize}) aşıldı.");

        var frame = new byte[1 + 2 + size + 1];
        frame[0] = BudsMsg.SOM;
        frame[1] = (byte)(size & 0xFF);
        frame[2] = (byte)(size >> 8);
        frame[3] = msgId;
        if (!payload.IsEmpty)
            payload.CopyTo(frame.AsSpan(4));

        ushort crc = BudsCrc16.Compute(frame.AsSpan(3, 1 + payload.Length));
        frame[4 + payload.Length] = (byte)(crc & 0xFF);
        frame[5 + payload.Length] = (byte)(crc >> 8);
        frame[6 + payload.Length] = BudsMsg.EOM;
        return frame;
    }

    public static byte[] Encode(byte msgId) => Encode(msgId, ReadOnlySpan<byte>.Empty);
}

/// <summary>
/// Parçalı okumalara, tek okumada birden çok çerçeveye, gürültüye, bozuk CRC'ye ve hatalı EOM/boyut başlıklarına
/// dayanıklı akış çerçeve okuyucusu.
/// </summary>
public sealed class BudsFrameReader
{
    // Tek çerçeve en fazla 1 + 2 + 1023 + 1 = 1027 bayt olur; tampon üst sınırı bellek taşmasını önler.
    const int MaxBufferBytes = 16 * 1024;
    readonly List<byte> _buf = new();

    public void Reset() => _buf.Clear();

    public IReadOnlyList<BudsFrame> Push(ReadOnlySpan<byte> data)
    {
        var frames = new List<BudsFrame>();
        if (!data.IsEmpty)
        {
            for (int i = 0; i < data.Length; i++)
                _buf.Add(data[i]);
            if (_buf.Count > MaxBufferBytes)
                _buf.RemoveRange(0, _buf.Count - MaxBufferBytes);
        }

        while (_buf.Count > 0)
        {
            int som = _buf.IndexOf(BudsMsg.SOM);
            if (som < 0)
            {
                _buf.Clear();
                break;
            }
            if (som > 0)
                _buf.RemoveRange(0, som);

            if (_buf.Count < 3)
                break;

            ushort header = (ushort)(_buf[1] | (_buf[2] << 8));
            int rawSize = header & ~(BudsMsg.FlagRequestResponse | BudsMsg.FlagFragment);
            if (rawSize < BudsMsg.MinFrameSize || rawSize > BudsMsg.MaxFrameSize)
            {
                // Geçersiz veya üst sınırı aşan boyut: bu 0xFD baytını atlayıp sonraki SOM'a yeniden hizalan.
                _buf.RemoveAt(0);
                continue;
            }

            int totalLen = 4 + rawSize; // SOM(1) + header(2) + size + EOM(1)
            if (_buf.Count < totalLen)
                break;

            if (_buf[3 + rawSize] != BudsMsg.EOM)
            {
                _buf.RemoveAt(0);
                continue;
            }

            var span = CollectionsMarshal.AsSpan(_buf);
            int bodyLen = rawSize - 2; // msgId + payload
            ushort expectedCrc = (ushort)(span[3 + bodyLen] | (span[4 + bodyLen] << 8));
            ushort actualCrc = BudsCrc16.Compute(span.Slice(3, bodyLen));
            if (actualCrc != expectedCrc)
            {
                _buf.RemoveAt(0);
                continue;
            }

            byte msgId = span[3];
            byte[] payload = bodyLen > 1 ? span.Slice(4, bodyLen - 1).ToArray() : Array.Empty<byte>();
            bool flag1000 = (header & BudsMsg.FlagRequestResponse) != 0;
            bool isFragment = (header & BudsMsg.FlagFragment) != 0;
            frames.Add(new BudsFrame(msgId, payload, isFragment, flag1000));
            _buf.RemoveRange(0, totalLen);
        }

        return frames;
    }
}
