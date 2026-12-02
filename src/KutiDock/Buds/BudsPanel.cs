using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Core.Buds;
using KutiDock.Tiles;

namespace KutiDock.Buds
{
    /// <summary>
    /// Galaxy Buds açılır denetim paneli. LimitsTile/StorageTile ile aynı Popup + OutsideCloser mekanizmasını
    /// kullanır; Apple HIG renkleri (Native.SystemDark() uyumlu açık/koyu tema, 12 px köşe, 16 px boşluk) kendi içindedir.
    /// </summary>
    internal sealed class BudsPanel
    {
        static readonly FontFamily HigFont = new("Segoe UI Variable Text, Segoe UI Variable Display, Segoe UI");
        static readonly Brush Accent = Theme.B("#0A84FF");
        static readonly Brush Green = Theme.B("#30D158");
        static readonly Brush Orange = Theme.B("#FF9F0A");
        static readonly Brush Red = Theme.B("#FF453A");
        static readonly Brush Secondary = Theme.B("#8E8E93");

        sealed class Palette
        {
            public Brush Bg, Card, Text, Border, Track, SegBg;
            public static Palette Current()
            {
                bool dark = Native.SystemDark();
                return dark
                    ? new Palette
                    {
                        Bg = Theme.B("#1C1C1E"),
                        Card = Theme.B("#2C2C2E"),
                        Text = Theme.B("#FFFFFF"),
                        Border = Theme.B("#26FFFFFF"),
                        Track = Theme.B("#33FFFFFF"),
                        SegBg = Theme.B("#1F1F21"),
                    }
                    : new Palette
                    {
                        Bg = Theme.B("#F2F2F7"),
                        Card = Theme.B("#FFFFFF"),
                        Text = Theme.B("#1C1C1E"),
                        Border = Theme.B("#14000000"),
                        Track = Theme.B("#1F787880"),
                        SegBg = Theme.B("#E5E5EA"),
                    };
            }
        }

        readonly Palette _p = Palette.Current();
        readonly bool _adaptiveExperimental;
        readonly Action<BudsNoiseMode> _onNoise;
        readonly Action<bool> _onFindToggle;
        readonly Action _onDisconnect;

        readonly TextBlock _title, _headStatus;
        readonly (TextBlock Pct, TextBlock Hint, Bar Bar) _left, _right, _case;
        readonly UIElement _controlsCard, _unavailableCard;
        readonly TextBlock _unavailText, _unavailHint;
        readonly Dictionary<BudsNoiseMode, (Border Box, TextBlock Label, TextBlock Sub)> _segments = new();
        readonly Border _findBtn;
        readonly TextBlock _findBtnText;
        readonly DispatcherTimer _optimisticTimer;

        BudsNoiseMode? _confirmedMode;
        BudsNoiseMode? _optimisticMode;
        bool _ringing;

        public Popup Popup { get; }

        public BudsPanel(
            FrameworkElement anchor,
            DockEdge edge,
            string deviceName,
            bool adaptiveExperimental,
            BudsSppState sppState,
            BudsStatus status,
            bool ringing,
            Action<BudsNoiseMode> onNoise,
            Action<bool> onFindToggle,
            Action onDisconnect)
        {
            _adaptiveExperimental = adaptiveExperimental;
            _onNoise = onNoise;
            _onFindToggle = onFindToggle;
            _onDisconnect = onDisconnect;
            _optimisticTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _optimisticTimer.Tick += (_, _) => { _optimisticTimer.Stop(); _optimisticMode = null; RenderSegments(); };

            var root = new StackPanel { Width = 304 };

            // Başlık + küçük "Bağlı" durumu
            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var statusRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            statusRow.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Green, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            _headStatus = HigText("Bağlı", 12, Secondary, FontWeights.Medium);
            statusRow.Children.Add(_headStatus);
            DockPanel.SetDock(statusRow, Dock.Right);
            header.Children.Add(statusRow);
            _title = HigText(string.IsNullOrWhiteSpace(deviceName) ? "Galaxy Buds3 Pro" : deviceName, 16, _p.Text, FontWeights.SemiBold, 215);
            header.Children.Add(_title);
            root.Children.Add(header);

            // Pil kartı: Sol, Sağ, Kutu
            var batCard = Card();
            var batStack = new StackPanel();
            _left = BatteryRow("Sol");
            _right = BatteryRow("Sağ");
            _case = BatteryRow("Kutu");
            batStack.Children.Add(WrapRow(_left, first: true));
            batStack.Children.Add(WrapRow(_right, first: false));
            batStack.Children.Add(WrapRow(_case, first: false));
            batCard.Child = batStack;
            root.Children.Add(batCard);

            // Denetim kanalı yok / Resmi uygulama bağlı kartı
            var unavail = Card();
            var uStack = new StackPanel();
            _unavailText = HigText("", 13, Secondary, FontWeights.SemiBold);
            _unavailText.TextWrapping = TextWrapping.Wrap;
            _unavailHint = HigText("", 11, Secondary);
            _unavailHint.TextWrapping = TextWrapping.Wrap;
            _unavailHint.Margin = new Thickness(0, 4, 0, 0);
            uStack.Children.Add(_unavailText);
            uStack.Children.Add(_unavailHint);
            unavail.Child = uStack;
            _unavailableCard = unavail;
            root.Children.Add(_unavailableCard);

            // Denetim kartı: iOS tarzı segmentli ses modu + Kulaklığı çaldır
            var ctrlCard = Card();
            var ctrlStack = new StackPanel();
            var modeLbl = HigText("Gürültü denetimi", 12, Secondary, FontWeights.SemiBold);
            modeLbl.Margin = new Thickness(0, 0, 0, 8);
            ctrlStack.Children.Add(modeLbl);
            ctrlStack.Children.Add(BuildSegmentedControl());

            _findBtnText = HigText("Kulaklığı çaldır", 13, _p.Text, FontWeights.SemiBold);
            _findBtnText.HorizontalAlignment = HorizontalAlignment.Center;
            _findBtn = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = _p.SegBg,
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 12, 0, 0),
                Cursor = Cursors.Hand,
                Child = _findBtnText,
            };
            _findBtn.MouseLeftButtonUp += (_, e) => { _onFindToggle(!_ringing); e.Handled = true; };
            ctrlStack.Children.Add(_findBtn);

            var warn = HigText("Kulaktaysa çıkarın — ses yüksek", 11, Secondary);
            warn.Margin = new Thickness(2, 6, 2, 0);
            warn.HorizontalAlignment = HorizontalAlignment.Center;
            ctrlStack.Children.Add(warn);

            ctrlCard.Child = ctrlStack;
            _controlsCard = ctrlCard;
            root.Children.Add(_controlsCard);

            // Bağlantıyı kes düğmesi (denetim kanalı kapalıyken de her zaman erişilebilir)
            var discText = HigText("Bağlantıyı kes", 13, Red, FontWeights.SemiBold);
            discText.HorizontalAlignment = HorizontalAlignment.Center;
            var discBtn = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = _p.Card,
                BorderBrush = _p.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 10, 0, 0),
                Cursor = Cursors.Hand,
                Child = discText,
            };
            discBtn.MouseLeftButtonUp += (_, e) => { _onDisconnect(); e.Handled = true; };
            root.Children.Add(discBtn);

            Popup = Pop.Make(anchor, root, edge);
            if (Popup.Child is Border outer)
            {
                outer.Background = _p.Bg;
                outer.BorderBrush = _p.Border;
                outer.BorderThickness = new Thickness(1);
                outer.CornerRadius = new CornerRadius(12);
                outer.Padding = new Thickness(16);
            }
            Popup.Closed += (_, _) => _optimisticTimer.Stop();

            Update(sppState, status, ringing);
        }

        public void Update(BudsSppState sppState, BudsStatus status, bool ringing)
        {
            _ringing = ringing;
            bool sppOk = sppState == BudsSppState.Connected;

            var shownStatus = sppOk ? status : BudsStatus.Empty;
            UpdateBatteryRow(_left, shownStatus.BatteryLeft, sppOk ? shownStatus.PlacementLeft : BudsPlacement.Unknown);
            UpdateBatteryRow(_right, shownStatus.BatteryRight, sppOk ? shownStatus.PlacementRight : BudsPlacement.Unknown);
            UpdateBatteryRow(_case, shownStatus.BatteryCase, BudsPlacement.Unknown);

            _controlsCard.Visibility = sppOk ? Visibility.Visible : Visibility.Collapsed;
            _unavailableCard.Visibility = sppOk ? Visibility.Collapsed : Visibility.Visible;

            if (!sppOk)
            {
                _unavailText.Text = BudsStatusFormat.ChannelStatusText(sppState);
                _unavailHint.Text = sppState == BudsSppState.OfficialAppConnected
                    ? "Pil ve ses modu denetimi için Samsung Galaxy Buds uygulamasını kapatın."
                    : sppState == BudsSppState.Connecting
                        ? "Kulaklıkla denetim bağlantısı kuruluyor…"
                        : "Yalnızca ses bağlantısı (bağla / kes) kullanılabilir.";
                _optimisticMode = null;
                _optimisticTimer.Stop();
                return;
            }

            if (status.NoiseMode is { } reported)
            {
                if (_optimisticMode != null && reported != _optimisticMode && _confirmedMode != reported)
                {
                    // Kulaklık farklı bir kip bildirdi: iyimser seçimi geri al.
                    _optimisticMode = null;
                    _optimisticTimer.Stop();
                }
                else if (_optimisticMode == reported)
                {
                    _optimisticMode = null;
                    _optimisticTimer.Stop();
                }
                _confirmedMode = reported;
            }
            RenderSegments();

            _findBtn.Background = ringing ? Orange : _p.SegBg;
            _findBtnText.Text = ringing ? "Durdur" : "Kulaklığı çaldır";
            _findBtnText.Foreground = ringing ? Brushes.White : _p.Text;
        }

        Border BuildSegmentedControl()
        {
            var items = new List<(BudsNoiseMode Mode, string Label, string Sub)>
            {
                (BudsNoiseMode.Anc, "Gürültü engelleme", null),
                (BudsNoiseMode.Ambient, "Ortam sesi", null),
                (BudsNoiseMode.Off, "Kapalı", null),
            };
            if (_adaptiveExperimental)
                items.Add((BudsNoiseMode.Adaptive, "Uyarlanabilir", "deneysel"));

            var grid = new UniformGrid { Rows = 1, Columns = items.Count };
            foreach (var (mode, label, sub) in items)
            {
                var lbl = HigText(label, 11, _p.Text, FontWeights.SemiBold);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.TextWrapping = TextWrapping.Wrap;
                lbl.TextAlignment = TextAlignment.Center;

                var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                stack.Children.Add(lbl);
                TextBlock subTb = null;
                if (sub != null)
                {
                    subTb = HigText(sub, 9, Secondary);
                    subTb.HorizontalAlignment = HorizontalAlignment.Center;
                    stack.Children.Add(subTb);
                }

                var seg = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(4, 7, 4, 7),
                    Margin = new Thickness(2),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Child = stack,
                };
                var captured = mode;
                seg.MouseLeftButtonUp += (_, e) =>
                {
                    _optimisticMode = captured;
                    _optimisticTimer.Stop();
                    _optimisticTimer.Start();
                    RenderSegments();
                    _onNoise(captured);
                    e.Handled = true;
                };
                _segments[captured] = (seg, lbl, subTb);
                grid.Children.Add(seg);
            }

            return new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = _p.SegBg,
                Padding = new Thickness(2),
                Child = grid,
            };
        }

        void RenderSegments()
        {
            var active = _optimisticMode ?? _confirmedMode;
            foreach (var kv in _segments)
            {
                bool selected = active == kv.Key;
                kv.Value.Box.Background = selected ? Accent : Brushes.Transparent;
                kv.Value.Label.Foreground = selected ? Brushes.White : _p.Text;
                if (kv.Value.Sub != null)
                    kv.Value.Sub.Foreground = selected ? Theme.B("#E5FFFFFF") : Secondary;
            }
        }

        Border Card() => new()
        {
            CornerRadius = new CornerRadius(12),
            Background = _p.Card,
            BorderBrush = _p.Border,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 10),
        };

        (TextBlock Pct, TextBlock Hint, Bar Bar) BatteryRow(string name)
        {
            var pct = HigText("—", 12, _p.Text, FontWeights.SemiBold);
            var hint = HigText("", 11, Secondary);
            hint.Margin = new Thickness(6, 0, 0, 0);
            var bar = new Bar { Height = 5, Value = 0, Track = _p.Track, Fill = Green, Margin = new Thickness(0, 5, 0, 0) };
            return (pct, hint, bar);
        }

        UIElement WrapRow((TextBlock Pct, TextBlock Hint, Bar Bar) row, bool first)
        {
            var name = row == _left ? "Sol" : row == _right ? "Sağ" : "Kutu";
            var top = new DockPanel();
            DockPanel.SetDock(row.Pct, Dock.Right);
            top.Children.Add(row.Pct);
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(HigText(name, 13, _p.Text, FontWeights.Medium));
            left.Children.Add(row.Hint);
            top.Children.Add(left);
            return new StackPanel
            {
                Margin = new Thickness(0, first ? 0 : 9, 0, 0),
                Children = { top, row.Bar },
            };
        }

        void UpdateBatteryRow((TextBlock Pct, TextBlock Hint, Bar Bar) row, int? percent, BudsPlacement placement)
        {
            row.Pct.Text = percent is { } v ? $"%{v}" : "—";
            row.Bar.Value = percent is { } pv ? Format.Clamp01(pv / 100.0) : 0;
            row.Bar.Fill = BudsStatusFormat.GetBatteryTier(percent) switch
            {
                BudsStatusFormat.BatteryTier.Red => Red,
                BudsStatusFormat.BatteryTier.Orange => Orange,
                BudsStatusFormat.BatteryTier.Green => Green,
                _ => _p.Track,
            };
            row.Bar.InvalidateVisual();

            bool chargingInCase = placement is BudsPlacement.InCase or BudsPlacement.InClosedCase;
            if (chargingInCase)
            {
                row.Hint.Text = percent is < 100 ? "⚡ Kutuda" : "Kutuda";
                row.Hint.Foreground = percent is < 100 ? Green : Secondary;
            }
            else
            {
                row.Hint.Text = BudsStatusFormat.PlacementHint(placement) ?? "";
                row.Hint.Foreground = Secondary;
            }
        }

        static TextBlock HigText(string text, double size, Brush fg, FontWeight? weight = null, double maxW = double.PositiveInfinity) => new()
        {
            Text = text,
            FontSize = size,
            Foreground = fg,
            FontFamily = HigFont,
            FontWeight = weight ?? FontWeights.Normal,
            MaxWidth = maxW,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }
}
