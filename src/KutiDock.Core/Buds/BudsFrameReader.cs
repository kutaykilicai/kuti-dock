using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace KutiDock.Core.Buds;

public sealed class BudsFrameReader
{
	private const int MaxBufferBytes = 16384;

	private readonly List<byte> _buf = new List<byte>();

	public void Reset()
	{
		_buf.Clear();
	}

	public IReadOnlyList<BudsFrame> Push(ReadOnlySpan<byte> data)
	{
		List<BudsFrame> list = new List<BudsFrame>();
		if (!data.IsEmpty)
		{
			for (int i = 0; i < data.Length; i++)
			{
				_buf.Add(data[i]);
			}
			if (_buf.Count > 16384)
			{
				_buf.RemoveRange(0, _buf.Count - 16384);
			}
		}
		while (_buf.Count > 0)
		{
			int num = _buf.IndexOf(253);
			if (num < 0)
			{
				_buf.Clear();
				break;
			}
			if (num > 0)
			{
				_buf.RemoveRange(0, num);
			}
			if (_buf.Count < 3)
			{
				break;
			}
			ushort num2 = (ushort)(_buf[1] | (_buf[2] << 8));
			int num3 = num2 & -12289;
			if (num3 < 3 || num3 > 1023)
			{
				_buf.RemoveAt(0);
				continue;
			}
			int num4 = 4 + num3;
			if (_buf.Count < num4)
			{
				break;
			}
			if (_buf[3 + num3] != 221)
			{
				_buf.RemoveAt(0);
				continue;
			}
			Span<byte> span = CollectionsMarshal.AsSpan(_buf);
			int num5 = num3 - 2;
			ushort num6 = (ushort)(span[3 + num5] | (span[4 + num5] << 8));
			if (BudsCrc16.Compute(span.Slice(3, num5)) != num6)
			{
				_buf.RemoveAt(0);
				continue;
			}
			byte msgId = span[3];
			byte[] payload = ((num5 > 1) ? span.Slice(4, num5 - 1).ToArray() : Array.Empty<byte>());
			bool flag = (num2 & 0x1000) != 0;
			bool isFragment = (num2 & 0x2000) != 0;
			list.Add(new BudsFrame(msgId, payload, isFragment, flag));
			_buf.RemoveRange(0, num4);
		}
		return list;
	}
}
