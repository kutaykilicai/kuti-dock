using System;

namespace KutiDock.Core;

public sealed class AutoHide
{
	private DateTime? _leftAt;

	private DateTime _holdUntil = DateTime.MinValue;

	public bool Shown { get; private set; } = true;

	public bool Update(bool atEdge, bool overDock, bool keep, DateTime now, TimeSpan delay)
	{
		if (!Shown)
		{
			if (!atEdge)
			{
				return false;
			}
			Shown = true;
			_leftAt = null;
			return true;
		}
		if (atEdge || overDock || keep || now < _holdUntil)
		{
			_leftAt = null;
			return false;
		}
		DateTime valueOrDefault = _leftAt.GetValueOrDefault();
		if (!_leftAt.HasValue)
		{
			valueOrDefault = now;
			_leftAt = valueOrDefault;
		}
		if (now - _leftAt.Value < delay)
		{
			return false;
		}
		Shown = false;
		_leftAt = null;
		return true;
	}

	public void Reset()
	{
		Shown = false;
		_leftAt = null;
		_holdUntil = DateTime.MinValue;
	}

	public void Peek(DateTime until)
	{
		Shown = true;
		_leftAt = null;
		if (until > _holdUntil)
		{
			_holdUntil = until;
		}
	}

	public static bool AtEdge(DockEdge edge, int x, int y, Box monitor, int band = 2)
	{
		if (!monitor.Contains(x, y))
		{
			return false;
		}
		return edge switch
		{
			DockEdge.Ust => y < monitor.Top + band, 
			DockEdge.Sol => x < monitor.Left + band, 
			DockEdge.Sag => x >= monitor.Right - band, 
			_ => y >= monitor.Bottom - band, 
		};
	}
}
