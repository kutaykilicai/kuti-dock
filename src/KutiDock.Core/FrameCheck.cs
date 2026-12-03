using System.Collections.Generic;

namespace KutiDock.Core;

public static class FrameCheck
{
	public const int LenientAfterMs = 700;

	public static bool AcceptFrame(uint[] pixels, int width, int height, double elapsedMs)
	{
		if (!HasDetail(pixels, width, height))
		{
			if (elapsedMs >= 700.0)
			{
				return HasDetail(pixels, width, height, 2);
			}
			return false;
		}
		return true;
	}

	public static bool HasDetail(uint[] pixels, int width, int height, int minColors = 6)
	{
		if (pixels == null || width <= 0 || height <= 0 || pixels.Length < width * height)
		{
			return false;
		}
		HashSet<uint> hashSet = new HashSet<uint>();
		for (int i = 0; i < 24; i++)
		{
			for (int j = 0; j < 24; j++)
			{
				int num = (int)(((double)j + 0.5) * (double)width / 24.0);
				int num2 = (int)(((double)i + 0.5) * (double)height / 24.0);
				uint num3 = pixels[num2 * width + num] & 0xFFFFFF;
				hashSet.Add(num3 & 0xE0E0E0);
				if (hashSet.Count >= minColors)
				{
					return true;
				}
			}
		}
		return false;
	}
}
