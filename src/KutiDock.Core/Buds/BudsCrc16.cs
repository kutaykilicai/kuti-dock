using System;

namespace KutiDock.Core.Buds;

public static class BudsCrc16
{
	private const ushort Polynomial = 4129;

	private static readonly ushort[] Table = BuildTable();

	private static ushort[] BuildTable()
	{
		ushort[] array = new ushort[256];
		for (int i = 0; i < 256; i++)
		{
			ushort num = (ushort)(i << 8);
			for (int j = 0; j < 8; j++)
			{
				num = (((num & 0x8000) != 0) ? ((ushort)((num << 1) ^ 0x1021)) : ((ushort)(num << 1)));
			}
			array[i] = num;
		}
		return array;
	}

	public static ushort Compute(ReadOnlySpan<byte> data)
	{
		ushort num = 0;
		for (int i = 0; i < data.Length; i++)
		{
			num = (ushort)((num << 8) ^ Table[((num >> 8) ^ data[i]) & 0xFF]);
		}
		return num;
	}
}
