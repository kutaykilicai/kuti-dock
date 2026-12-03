namespace KutiDock.Core;

public static class OutsideClick
{
	public const int WM_LBUTTONDOWN = 513;

	public const int WM_RBUTTONDOWN = 516;

	public const int WM_MBUTTONDOWN = 519;

	public const int WM_XBUTTONDOWN = 523;

	public const int WM_KEYDOWN = 256;

	public const int WM_SYSKEYDOWN = 260;

	public const int VK_ESCAPE = 27;

	public static bool IsPress(int msg)
	{
		switch (msg)
		{
		case 513:
		case 516:
		case 519:
		case 523:
			return true;
		default:
			return false;
		}
	}

	public static bool Closes(int msg, bool overOwnPopup, bool overAnchorDock)
	{
		if (IsPress(msg) && !overOwnPopup)
		{
			return !overAnchorDock;
		}
		return false;
	}

	public static bool IsEscape(int msg, int vk)
	{
		if ((msg == 256 || msg == 260) ? true : false)
		{
			return vk == 27;
		}
		return false;
	}
}
