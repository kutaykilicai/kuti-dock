// Kuti Dock 1.7.9 (özgün kod, MIT © 2026 Kutay Kılıç): üst menü çubuğu, açılır listeler ve Denetim Merkezi için ortak Liquid Glass tema ve hareket yardımcıları.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CoreMenuBarGlass = KutiDock.Core.MenuBarGlass;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

/// <summary>Menü çubuğu ve açılır cam pencerelerin ortak fırça, odak, animasyon ve hap oluşturucuları.</summary>
internal static class MenuBarGlassTheme
{
    public static readonly FontFamily Font = new(CoreMenuBarGlass.FontFamilyName);
    public static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public static MenuBarGlassSpec CurrentSpec() =>
        CoreMenuBarGlass.For(Theme.IsDark, Theme.TransparencyEnabled);

    public static bool AnimationsEnabled => SystemParameters.ClientAreaAnimation;

    public static Color FromArgb(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    public static SolidColorBrush FrozenBrush(uint argb)
    {
        var b = new SolidColorBrush(FromArgb(argb));
        b.Freeze();
        return b;
    }

    public static LinearGradientBrush VerticalGradient((double Offset, uint Argb)[] stops, bool ensureHitTest = false)
    {
        bool anyAlpha = !ensureHitTest;
        if (ensureHitTest)
        {
            foreach (var s in stops)
            {
                if ((s.Argb >> 24) > 0) { anyAlpha = true; break; }
            }
        }
        var col = new GradientStopCollection(stops.Length);
        foreach (var (offset, argb) in stops)
            col.Add(new GradientStop(FromArgb(anyAlpha ? argb : 0x01000000u), offset));
        var br = new LinearGradientBrush(col, new Point(0, 0), new Point(0, 1));
        br.Freeze();
        return br;
    }

    public static Brush PopupRimBrush(MenuBarGlassSpec spec) =>
        VerticalGradient([(0.0, spec.PopupRimTopArgb), (1.0, spec.PopupRimBottomArgb)]);

    /// <summary>Hover katmanı opaklığını 120 ms yumuşak geçişle (azaltılmış harekette anında) ayarlar.</summary>
    public static void AnimateHoverOpacity(UIElement overlay, bool show)
    {
        double target = show ? 1.0 : 0.0;
        int ms = MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.HoverFadeMs, AnimationsEnabled);
        if (ms <= 0)
        {
            overlay.BeginAnimation(UIElement.OpacityProperty, null);
            overlay.Opacity = target;
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        overlay.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(target, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
    }

    /// <summary>Açılır liste/panel açılış animasyonu (160 ms fade + 0.97→1 scale; azaltılmış harekette yok).</summary>
    public static void AnimateFlyoutOpen(Window window, FrameworkElement panel, Action? onSettled = null)
    {
        bool animate = AnimationsEnabled;
        double startScale = MenuBarMotionSpec.FlyoutInitialScale(animate);
        var scaleT = panel.RenderTransform as ScaleTransform ?? new ScaleTransform(startScale, startScale);
        scaleT.ScaleX = startScale;
        scaleT.ScaleY = startScale;
        panel.RenderTransform = scaleT;

        if (!animate)
        {
            window.BeginAnimation(UIElement.OpacityProperty, null);
            window.Opacity = 1.0;
            onSettled?.Invoke();
            return;
        }

        int ms = MenuBarMotionSpec.FlyoutOpenMs;
        var dur = TimeSpan.FromMilliseconds(ms);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        window.Opacity = 0.0;

        var fadeAnim = new DoubleAnimation(1.0, dur) { EasingFunction = ease };
        if (onSettled is not null)
            fadeAnim.Completed += (_, _) => onSettled();

        window.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        scaleT.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, dur) { EasingFunction = ease });
        scaleT.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, dur) { EasingFunction = ease });
    }

    /// <summary>Açılır cam pencereye sürekli köşe bölgesi ve gerçek DWM akrilik uygular (saydamlık kapalıysa kapatır).</summary>
    public static void ApplyPopupBackdrop(IntPtr hwnd, Border panel, double cornerRadiusDip, double scale, MenuBarGlassSpec spec, bool settled)
    {
        if (hwnd == IntPtr.Zero) return;
        int w = Math.Max(1, (int)Math.Round(panel.ActualWidth * scale));
        int h = Math.Max(1, (int)Math.Round(panel.ActualHeight * scale));
        double r = Math.Max(0, cornerRadiusDip * scale);
        GlassInterop.ApplySmoothRegion(hwnd, w, h, r);

        if (spec.Acrylic && settled)
        {
            panel.Background = VerticalGradient(spec.PopupFillStops, ensureHitTest: true);
            GlassInterop.SetBlur(hwnd, true, spec.PopupAcrylicTintAbgr);
        }
        else if (spec.Acrylic)
        {
            panel.Background = VerticalGradient(spec.PopupSlideFillStops, ensureHitTest: true);
            GlassInterop.SetBlur(hwnd, false);
        }
        else
        {
            panel.Background = FrozenBrush(spec.PopupOpaqueFillArgb);
            GlassInterop.SetBlur(hwnd, false);
        }
    }

    public static Style CreateFocusVisualStyle(uint accentArgb, double radius = 8)
    {
        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.SetValue(Border.BorderBrushProperty, FrozenBrush(accentArgb));
        borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(2));
        borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        borderFactory.SetValue(FrameworkElement.MarginProperty, new Thickness(-1));
        var template = new ControlTemplate { VisualTree = borderFactory };
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Etkileşimli bir Border/Panel öğesini klavye odağı görünür ve Enter/Boşluk ile tetiklenebilir yapar.</summary>
    public static void MakeAccessibleButton(FrameworkElement el, string automationName, Action onActivate, double focusRadius = 10)
    {
        AutomationProperties.SetName(el, automationName);
        el.Focusable = true;
        el.FocusVisualStyle = CreateFocusVisualStyle(CoreMenuBarGlass.AccentRgb, focusRadius);
        el.Cursor = Cursors.Hand;
        el.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space)
            {
                onActivate();
                e.Handled = true;
            }
        };
    }

    /// <summary>Görünüm ve etkileşimi kapsül hap olarak kuran hafif bileşen (120 ms hover fade, aktif vurgu).</summary>
    public sealed class GlassPill : Border
    {
        readonly Border _hoverLayer;
        readonly Border _activeLayer;
        bool _hovered;
        bool _active;

        public GlassPill(UIElement child, double horizontalPadding, bool showIdleSurface = true, double cornerRadius = 10.5, Thickness? margin = null)
        {
            ShowIdleSurface = showIdleSurface;
            CornerRadius = new CornerRadius(cornerRadius);
            BorderThickness = new Thickness(0);
            Margin = margin ?? new Thickness(2, 2, 2, 2);
            Height = 21;
            VerticalAlignment = VerticalAlignment.Center;
            ClipToBounds = true;
            Cursor = Cursors.Hand;

            _hoverLayer = new Border
            {
                CornerRadius = new CornerRadius(cornerRadius),
                BorderThickness = new Thickness(1),
                Opacity = 0,
                IsHitTestVisible = false,
            };
            _activeLayer = new Border
            {
                CornerRadius = new CornerRadius(cornerRadius),
                BorderThickness = new Thickness(1),
                Opacity = 0,
                IsHitTestVisible = false,
            };
            var idleBorder = new Border
            {
                CornerRadius = new CornerRadius(cornerRadius),
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false,
            };
            _idleBorderOverlay = idleBorder;
            var contentHost = new Border
            {
                Padding = new Thickness(horizontalPadding, 0, horizontalPadding, 0),
                Child = child,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var grid = new Grid();
            grid.Children.Add(idleBorder);
            grid.Children.Add(_hoverLayer);
            grid.Children.Add(_activeLayer);
            grid.Children.Add(contentHost);
            Child = grid;

            ToolTipService.SetInitialShowDelay(this, 600);
            MouseEnter += (_, _) => { _hovered = true; SyncState(animate: true); };
            MouseLeave += (_, _) => { _hovered = false; SyncState(animate: true); };
        }

        readonly Border _idleBorderOverlay;
        public bool ShowIdleSurface { get; }

        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            SyncState(animate: true);
        }

        public void ApplySpec(MenuBarGlassSpec spec)
        {
            Background = ShowIdleSurface ? FrozenBrush(spec.PillFillArgb) : Brushes.Transparent;
            _hoverLayer.Background = FrozenBrush(spec.PillHoverArgb);
            _hoverLayer.BorderBrush = FrozenBrush(spec.PillHoverBorderArgb);
            _activeLayer.Background = FrozenBrush(spec.PillActiveArgb);
            _activeLayer.BorderBrush = FrozenBrush(spec.PillActiveBorderArgb);
            _idleBorderOverlay.BorderBrush = ShowIdleSurface ? FrozenBrush(spec.PillBorderArgb) : Brushes.Transparent;
            SyncState(animate: false);
        }

        void SyncState(bool animate)
        {
            _idleBorderOverlay.Opacity = (!_active && !_hovered && ShowIdleSurface) ? 1.0 : 0.0;
            if (animate)
            {
                AnimateHoverOpacity(_hoverLayer, _hovered && !_active);
                AnimateHoverOpacity(_activeLayer, _active);
            }
            else
            {
                _hoverLayer.BeginAnimation(OpacityProperty, null);
                _hoverLayer.Opacity = _hovered && !_active ? 1.0 : 0.0;
                _activeLayer.BeginAnimation(OpacityProperty, null);
                _activeLayer.Opacity = _active ? 1.0 : 0.0;
            }
        }
    }

    /// <summary>Etkinleşmeyen açılır pencere için dışarı tıklama veya Esc tuşu denetimi.</summary>
    public static bool ShouldCloseOnOutsideInput(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        if ((NativeMethods.GetAsyncKeyState(0x1B /*VK_ESCAPE*/) & 0x8000) != 0) return true;
        bool down = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0
                    || (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0
                    || (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;
        if (!down || !NativeMethods.GetCursorPos(out var p) || !NativeMethods.GetWindowRect(hwnd, out var r)) return false;
        return p.X < r.Left || p.X > r.Right || p.Y < r.Top || p.Y > r.Bottom;
    }

    /// <summary>
    /// Apple sürekli köşeli (ContinuousCorner) cam panel: GDI SmoothRectRgn ile birebir aynı çokgeni
    /// çizerek akrilik kesim kenarını, dış hairline çerçeveyi ve iç üst speküler parlamayı hizalar.
    /// </summary>
    public sealed class GlassPlate : Border
    {
        public Brush? RimBrush { get; set; }
        double _w = -1, _h = -1, _r = -1, _t = -1;
        StreamGeometry? _clipGeo, _strokeGeo, _rimGeo;
        Brush? _penBrush, _rimBrush;
        double _penThick = -1;
        Pen? _pen, _rimPen;

        void EnsureGeometry(double w, double h)
        {
            double r = CornerRadius.TopLeft, t = BorderThickness.Left;
            if (w <= 0 || h <= 0) { _clipGeo = _strokeGeo = _rimGeo = null; _w = w; _h = h; _r = r; _t = t; return; }
            if (w == _w && h == _h && r == _r && t == _t) return;
            _w = w; _h = h; _r = r; _t = t;
            _clipGeo = BuildGeometry(w, h, r, 0);
            _strokeGeo = t > 0 && w > t && h > t ? BuildGeometry(w, h, r, t / 2.0) : null;
            _rimGeo = w > 3 && h > 3 ? BuildGeometry(w, h, r, 1.5) : null;
        }

        static StreamGeometry? BuildGeometry(double w, double h, double r, double inset)
        {
            double iw = w - inset * 2, ih = h - inset * 2;
            if (iw <= 0 || ih <= 0) return null;
            var pts = ContinuousCorner.RoundedRect(iw, ih, Math.Max(0, r - inset));
            if (pts.Count < 3) return null;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(pts[0].X + inset, pts[0].Y + inset), true, true);
                for (int i = 1; i < pts.Count; i++)
                    ctx.LineTo(new Point(pts[i].X + inset, pts[i].Y + inset), true, false);
            }
            g.Freeze();
            return g;
        }

        void UpdateClip(double w, double h)
        {
            EnsureGeometry(w, h);
            if (!ReferenceEquals(Clip, _clipGeo)) Clip = _clipGeo;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var s = base.ArrangeOverride(finalSize);
            UpdateClip(s.Width, s.Height);
            return s;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateClip(sizeInfo.NewSize.Width, sizeInfo.NewSize.Height);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            EnsureGeometry(w, h);
            if (_clipGeo is null) return;
            if (Background is not null) dc.DrawGeometry(Background, null, _clipGeo);
            double t = BorderThickness.Left;
            if (BorderBrush is not null && t > 0 && _strokeGeo is not null)
            {
                if (!ReferenceEquals(_penBrush, BorderBrush) || _penThick != t)
                {
                    _penBrush = BorderBrush;
                    _penThick = t;
                    _pen = new Pen(BorderBrush, t) { LineJoin = PenLineJoin.Round };
                    if (_pen.CanFreeze) _pen.Freeze();
                }
                dc.DrawGeometry(null, _pen, _strokeGeo);
            }
            if (RimBrush is not null && _rimGeo is not null)
            {
                if (!ReferenceEquals(_rimBrush, RimBrush))
                {
                    _rimBrush = RimBrush;
                    _rimPen = new Pen(RimBrush, 1) { LineJoin = PenLineJoin.Round };
                    if (_rimPen.CanFreeze) _rimPen.Freeze();
                }
                dc.DrawGeometry(null, _rimPen, _rimGeo);
            }
        }
    }
}
