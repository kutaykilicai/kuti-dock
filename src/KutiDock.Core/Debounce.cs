using System;

namespace KutiDock.Core;

public sealed class Debounce
{
	private readonly int _on;

	private readonly int _off;

	private int _count;

	private bool _pending;

	public bool State { get; private set; }

	public Debounce(int ticks)
		: this(ticks, ticks)
	{
	}

	public Debounce(int onTicks, int offTicks)
	{
		_on = Math.Max(1, onTicks);
		_off = Math.Max(1, offTicks);
	}

	public bool Observe(bool value)
	{
		if (value == State)
		{
			_count = 0;
			return false;
		}
		if (value != _pending)
		{
			_pending = value;
			_count = 0;
		}
		if (++_count < (value ? _on : _off))
		{
			return false;
		}
		State = value;
		_count = 0;
		return true;
	}
}
