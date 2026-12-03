using System;

namespace KutiDock.Core.Buds;

public static class BudsFrameCodec
{
	public static byte[] Encode(byte msgId, ReadOnlySpan<byte> payload)
	{
		int num = 1 + payload.Length + 2;
		if (num > 1023)
		{
			throw new ArgumentOutOfRangeException("payload", $"Çerçeve boyutu üst sınırı ({1023}) aşıldı.");
		}
		byte[] array = new byte[3 + num + 1];
		array[0] = 253;
		array[1] = (byte)(num & 0xFF);
		array[2] = (byte)(num >> 8);
		array[3] = msgId;
		if (!payload.IsEmpty)
		{
			payload.CopyTo(array.AsSpan(4));
		}
		ushort num2 = BudsCrc16.Compute(array.AsSpan(3, 1 + payload.Length));
		array[4 + payload.Length] = (byte)(num2 & 0xFF);
		array[5 + payload.Length] = (byte)(num2 >> 8);
		array[6 + payload.Length] = 221;
		return array;
	}

	public static byte[] Encode(byte msgId)
	{
		return Encode(msgId, ReadOnlySpan<byte>.Empty);
	}
}
