namespace KutiDock.Core;

public sealed class CaptureBuffer
{
	private uint[]? _spare;

	public uint[]? Take()
	{
		uint[]? spare = _spare;
		_spare = null;
		return spare;
	}

	public void Give(uint[]? pixels)
	{
		if (pixels != null)
		{
			_spare = pixels;
		}
	}

	public static uint[] Fit(uint[]? buffer, int length)
	{
		if (buffer == null || buffer.Length != length)
		{
			return new uint[length];
		}
		return buffer;
	}
}
