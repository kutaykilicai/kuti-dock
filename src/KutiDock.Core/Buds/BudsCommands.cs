using System;

namespace KutiDock.Core.Buds;

public static class BudsCommands
{
	public static byte[] SetNoiseControl(BudsNoiseMode mode)
	{
		byte reference = (byte)mode;
		return BudsFrameCodec.Encode(120, new ReadOnlySpan<byte>(in reference));
	}

	public static byte[] FindStart()
	{
		return BudsFrameCodec.Encode(160);
	}

	public static byte[] FindStop()
	{
		return BudsFrameCodec.Encode(161);
	}
}
