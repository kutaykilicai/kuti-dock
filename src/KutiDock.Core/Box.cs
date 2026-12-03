namespace KutiDock.Core;

public readonly record struct Box(int Left, int Top, int Right, int Bottom)
{
	public bool Contains(int x, int y, int pad = 0)
	{
		if (x >= Left - pad && x < Right + pad && y >= Top - pad)
		{
			return y < Bottom + pad;
		}
		return false;
	}
}
