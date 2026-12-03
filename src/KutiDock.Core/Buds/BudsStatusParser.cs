using System;

namespace KutiDock.Core.Buds;

public static class BudsStatusParser
{
	public static BudsStatus Apply(BudsStatus current, BudsFrame frame)
	{
		if (frame.IsFragment)
		{
			return current;
		}
		return frame.MsgId switch
		{
			96 => ParseStatusPayload(current, frame.Payload, 0), 
			97 => ParseStatusPayload(current, frame.Payload, 1), 
			119 => ParseNoiseControl(current, frame.Payload), 
			_ => current, 
		};
	}

	private static BudsStatus ParseStatusPayload(BudsStatus current, byte[] payload, int offset)
	{
		int num = 1 + offset;
		int num2 = 2 + offset;
		int num3 = 5 + offset;
		int num4 = 6 + offset;
		BudsPlacement budsPlacement = current.PlacementLeft;
		BudsPlacement budsPlacement2 = current.PlacementRight;
		if (payload.Length > num3)
		{
			byte num5 = payload[num3];
			budsPlacement = DecodePlacement((num5 >> 4) & 0xF);
			budsPlacement2 = DecodePlacement(num5 & 0xF);
		}
		int? batteryLeft = ((payload.Length > num) ? DecodeBudBattery(payload[num], budsPlacement) : current.BatteryLeft);
		int? batteryRight = ((payload.Length > num2) ? DecodeBudBattery(payload[num2], budsPlacement2) : current.BatteryRight);
		int? batteryCase = ((payload.Length > num4) ? DecodeCaseBattery(payload[num4]) : current.BatteryCase);
		return current with
		{
			BatteryLeft = batteryLeft,
			BatteryRight = batteryRight,
			BatteryCase = batteryCase,
			PlacementLeft = budsPlacement,
			PlacementRight = budsPlacement2
		};
	}

	private static BudsStatus ParseNoiseControl(BudsStatus current, byte[] payload)
	{
		if (payload.Length < 1)
		{
			return current;
		}
		byte b = payload[0];
		if (b > 3)
		{
			return current;
		}
		return current with
		{
			NoiseMode = (BudsNoiseMode)b
		};
	}

	private static BudsPlacement DecodePlacement(int nibble)
	{
		return nibble switch
		{
			1 => BudsPlacement.Wearing, 
			2 => BudsPlacement.NotWearing, 
			3 => BudsPlacement.InCase, 
			4 => BudsPlacement.InClosedCase, 
			_ => BudsPlacement.Unknown, 
		};
	}

	private static int? DecodeBudBattery(byte raw, BudsPlacement placement)
	{
		if (raw > 100)
		{
			return null;
		}
		if (raw == 0 && placement == BudsPlacement.Unknown)
		{
			return null;
		}
		return Math.Clamp((int)raw, 0, 100);
	}

	private static int? DecodeCaseBattery(byte raw)
	{
		if (raw > 100)
		{
			return null;
		}
		return Math.Clamp((int)raw, 0, 100);
	}
}
