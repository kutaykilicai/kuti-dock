using System;

namespace KutiDock.Mac.Interop;

internal struct RECT : IEquatable<RECT>
{
	public int Left;

	public int Top;

	public int Right;

	public int Bottom;

	public readonly int Width => Right - Left;

	public readonly int Height => Bottom - Top;

	public RECT(int left, int top, int right, int bottom)
	{
		Left = left;
		Top = top;
		Right = right;
		Bottom = bottom;
	}

	public readonly bool Equals(RECT o)
	{
		if (Left == o.Left && Top == o.Top && Right == o.Right)
		{
			return Bottom == o.Bottom;
		}
		return false;
	}

	public override readonly bool Equals(object? obj)
	{
		if (obj is RECT o)
		{
			return Equals(o);
		}
		return false;
	}

	public override readonly int GetHashCode()
	{
		return HashCode.Combine(Left, Top, Right, Bottom);
	}

	public override readonly string ToString()
	{
		return $"({Left},{Top})-({Right},{Bottom})";
	}
}
