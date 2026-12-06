using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Glass;

/// <summary>
/// A background layer that applies the liquid-glass shader to a captured backdrop.
/// Placed BEHIND icons/text. Falls back to invisible when disabled or unavailable.
/// </summary>
internal sealed class LiquidGlassLayer : Border, IDisposable
{
    private readonly bool _isMenuBar;
    private readonly Window _owner;
    private BackdropCapture? _capture;
    private LiquidGlassEffect? _effect;
    private bool _enabled;
    private float[]? _constants;
    private bool _disposed;

    public LiquidGlassLayer(Window owner, bool isMenuBar)
    {
        _owner = owner;
        _isMenuBar = isMenuBar;
        base.IsHitTestVisible = false;
        base.ClipToBounds = true;
    }

    public bool Enabled => _enabled;

    public void Apply(LiquidGlassPreset? preset, int intensity, bool dark)
    {
        if (_disposed)
        {
            return;
        }
        bool shaderReady = LiquidGlassShader.LoadPixelShader() != null;
        if (!LiquidGlassOptics.ShouldEnableLayer(preset, shaderReady))
        {
            SetEnabled(false);
            return;
        }
        double size = _isMenuBar ? 26.0 : Math.Max(ActualWidth, ActualHeight);
        double cornerRadius = _isMenuBar ? 0.0 : 6.0;
        _constants = LiquidGlassOptics.Pack(preset, intensity, dark, size, cornerRadius);
        SetEnabled(true);
        _effect ??= new LiquidGlassEffect();
        _effect.SetConstants(_constants);
        if (_capture == null)
        {
            _capture = new BackdropCapture(_owner);
            _capture.Changed += OnCaptureChanged;
        }
        _capture.RequestCapture();
        UpdateBrushes();
    }

    private void SetEnabled(bool enabled)
    {
        if (_enabled == enabled)
        {
            return;
        }
        _enabled = enabled;
        base.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        try
        {
            nint handle = new WindowInteropHelper(_owner).Handle;
            if (handle != IntPtr.Zero)
            {
                NativeMethods.SetWindowDisplayAffinity(handle, enabled ? NativeMethods.WDA_EXCLUDEFROMCAPTURE : NativeMethods.WDA_NONE);
            }
            else
            {
                _owner.SourceInitialized += OnOwnerSourceInitialized;
            }
        }
        catch
        {
        }
    }

    private void OnOwnerSourceInitialized(object? sender, EventArgs e)
    {
        _owner.SourceInitialized -= OnOwnerSourceInitialized;
        try
        {
            nint handle = new WindowInteropHelper(_owner).Handle;
            if (handle != IntPtr.Zero)
            {
                NativeMethods.SetWindowDisplayAffinity(handle, _enabled ? NativeMethods.WDA_EXCLUDEFROMCAPTURE : NativeMethods.WDA_NONE);
            }
        }
        catch
        {
        }
    }

    private void OnCaptureChanged()
    {
        if (_disposed)
        {
            return;
        }
        UpdateBrushes();
    }

    private void UpdateBrushes()
    {
        if (_capture == null || _effect == null)
        {
            return;
        }
        Brush? sharp = _capture.SharpBrush;
        Brush? frost = _capture.FrostBrush;
        if (sharp == null || frost == null)
        {
            return;
        }
        _effect.Input = sharp;
        _effect.Frost = frost;
        base.Background = new VisualBrush
        {
            Visual = new Border
            {
                Width = Math.Max(ActualWidth, 1.0),
                Height = Math.Max(ActualHeight, 1.0),
                Background = sharp,
                Effect = _effect
            }
        };
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (_enabled && _capture != null)
        {
            _capture.RequestCapture();
        }
    }

    public void RequestCapture()
    {
        _capture?.RequestCapture();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _capture?.Dispose();
            _capture = null;
        }
    }
}
