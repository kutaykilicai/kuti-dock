using System;
using System.Windows.Media.Animation;
using KutiDock.Core;

namespace KutiDock.Mac.Glass;

/// <summary>
/// Reuses the existing KutiDock.Core spring math to animate the rim highlight
/// toward the hovered icon. No new DispatcherTimer.
/// </summary>
internal sealed class LiquidGlassSpring
{
    private double _position;
    private double _velocity;
    private readonly SpringSpec _spec;

    public LiquidGlassSpring(SpringSpec spec)
    {
        _spec = spec;
    }

    public double Position => _position;

    public void SetTarget(double target)
    {
        // one large step toward the target; render loop will call Tick with dt
        var (x, v) = Spring.Step(_position, _velocity, target, 0.05, _spec);
        _position = x;
        _velocity = v;
    }

    public void Tick(double dt)
    {
        var (x, v) = Spring.Step(_position, _velocity, _position, dt, _spec);
        _position = x;
        _velocity = v;
    }

    public void Reset(double position)
    {
        _position = position;
        _velocity = 0.0;
    }
}
