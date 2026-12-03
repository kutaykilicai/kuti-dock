namespace KutiDock.Core.Buds;

public static class BudsMsg
{
	public const byte SOM = 253;

	public const byte EOM = 221;

	public const ushort SizeMask = 1023;

	public const ushort FlagRequestResponse = 4096;

	public const ushort FlagFragment = 8192;

	public const int MaxFrameSize = 1023;

	public const int MinFrameSize = 3;

	public const byte STATUS_UPDATED = 96;

	public const byte EXTENDED_STATUS_UPDATED = 97;

	public const byte NOISE_CONTROLS_UPDATE = 119;

	public const byte SET_NOISE_CONTROLS = 120;

	public const byte FIND_MY_EARBUDS_START = 160;

	public const byte FIND_MY_EARBUDS_STOP = 161;
}
