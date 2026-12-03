using System;
using System.Diagnostics;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock;

internal sealed class SpringRun
{
	private static readonly Stopwatch Clock = Stopwatch.StartNew();

	private double _x;

	private double _v;

	private double _target;

	private double _last;

	private SpringSpec _spec;

	private Action _done;

	public Action<double> Apply;

	private bool _on;

	public double Value => _x;

	public double Target => _target;

	public SpringRun(double x, Action<double> apply)
	{
		_x = (_target = x);
		Apply = apply;
	}

	public void To(double target, SpringSpec spec, Action done = null)
	{
		_target = target;
		_spec = spec;
		_done = done;
		if (!_on)
		{
			_on = true;
			_last = Clock.Elapsed.TotalSeconds;
			CompositionTarget.Rendering += Tick;
		}
	}

	public void Kick(double velocity, SpringSpec spec)
	{
		_v += velocity;
		To(_target, spec, _done);
	}

	public void Jump(double x)
	{
		Stop();
		_x = (_target = x);
		_v = 0.0;
		_done = null;
		Apply?.Invoke(x);
	}

	private void Stop()
	{
		if (_on)
		{
			_on = false;
			CompositionTarget.Rendering -= Tick;
		}
	}

	private void Tick(object sender, EventArgs e)
	{
		double totalSeconds = Clock.Elapsed.TotalSeconds;
		double dt = Math.Clamp(totalSeconds - _last, 0.0, 0.05);
		_last = totalSeconds;
		(_x, _v) = Spring.Step(_x, _v, _target, dt, _spec);
		if (Spring.Settled(_x, _v, _target))
		{
			_x = _target;
			_v = 0.0;
			Stop();
		}
		Apply?.Invoke(_x);
		if (!_on)
		{
			Action done = _done;
			_done = null;
			done?.Invoke();
		}
	}
}
