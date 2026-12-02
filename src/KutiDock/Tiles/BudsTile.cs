using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using KutiDock.Buds;
using KutiDock.Core.Buds;

namespace KutiDock.Tiles
{
    /// <summary>
    /// Galaxy Buds 3 Pro dock kartı: bağlantı durumu + L/R pil özeti.
    /// Bağlı değilse tıkla -> ses bağlantısı kur; bağlıysa tıkla -> Apple HIG denetim panelini aç;
    /// cihaz seçilmemişse -> Ayarlar'ı aç. Sağ tık menüsünde "Bağlantıyı kes" vardır.
    /// </summary>
    internal sealed class BudsTile : Tile, IDisposable
    {
        static readonly ConditionalWeakTable<Services, BudsTile> ActiveByServices = new();

        public override string Id => "buds";

        readonly Action _openSettings;
        readonly Ellipse _dot;
        readonly TextBlock _state;
        readonly BudsAudio _audio = new();
        readonly BudsSpp _spp = new();

        BudsPanel _panel;
        Window _ownerWindow;
        DateTime _nextPoll = DateTime.MinValue;
        bool _pollBusy, _actionBusy, _disconnecting, _disposed;
        bool _audioFound, _audioConnected, _ringing, _lastDisconnectFailed;
        BudsSppState _sppState = BudsSppState.Disconnected;
        BudsStatus _status = BudsStatus.Empty;

        public BudsTile(Services s, Theme t, Action openSettings) : base(s, t)
        {
            _openSettings = openSettings;

            if (ActiveByServices.TryGetValue(s, out var prev) && !ReferenceEquals(prev, this))
            {
                try { prev.Dispose(); } catch (Exception) { }
            }
            ActiveByServices.AddOrUpdate(s, this);

            _dot = new Ellipse
            {
                Width = 8 * K,
                Height = 8 * K,
                Fill = t.FgDim,
                Margin = new Thickness(0, 0, 6 * K, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            _state = Txt("", 10, true);
            Child = Row(_dot, Col(Txt("Buds", 11, w: FontWeights.SemiBold), _state));

            OnClick(OnLeftClick);
            Ui.PressEffect(this);
            ContextMenu = BuildMenu();

            _spp.Changed += OnSppChanged;
            Loaded += OnLoaded;
            Dispatcher.ShutdownStarted += OnShutdownStarted;

            Render();
            Refresh();
        }

        ContextMenu BuildMenu()
        {
            var m = new ContextMenu();
            OutsideCloser.Attach(m, S.Settings.Edge);

            var openPanel = new MenuItem { Header = "Paneli aç" };
            openPanel.Click += (_, _) => OpenPanel();

            var connect = new MenuItem { Header = "Bağlan" };
            connect.Click += (_, _) => _ = ConnectAsync();

            var disconnect = new MenuItem { Header = "Bağlantıyı kes" };
            disconnect.Click += (_, _) => _ = DisconnectAsync();

            var settings = new MenuItem { Header = "Galaxy Buds ayarları…" };
            settings.Click += (_, _) => _openSettings();

            m.Opened += (_, _) =>
            {
                bool configured = TryConfiguredDevice(out _, out _);
                openPanel.IsEnabled = configured && _audioConnected;
                connect.IsEnabled = configured && !_audioConnected && !_actionBusy;
                disconnect.IsEnabled = configured && _audioConnected && !_actionBusy;
            };

            m.Items.Add(openPanel);
            m.Items.Add(connect);
            m.Items.Add(disconnect);
            m.Items.Add(new Separator());
            m.Items.Add(settings);
            return m;
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_disposed || _ownerWindow != null) return;
            _ownerWindow = Window.GetWindow(this);
            if (_ownerWindow != null)
                _ownerWindow.Closed += OnOwnerClosed;
        }

        void OnOwnerClosed(object sender, EventArgs e) => Dispose();
        void OnShutdownStarted(object sender, EventArgs e) => Dispose();

        public override void Refresh()
        {
            if (_disposed || _pollBusy || _actionBusy || DateTime.UtcNow < _nextPoll) return;
            _nextPoll = DateTime.UtcNow.AddSeconds(3);
            _ = PollAsync();
        }

        async Task PollAsync()
        {
            if (_disposed) return;
            if (!TryConfiguredDevice(out ulong addr, out string name))
            {
                _audioFound = false;
                _audioConnected = false;
                _spp.SetTarget(0, false);
                Render();
                return;
            }

            _pollBusy = true;
            try
            {
                var st = await Task.Run(() => _audio.Query(addr, name));
                if (_disposed) return;
                _audioFound = st.Found;
                _audioConnected = st.Connected;
                if (!_audioConnected) _lastDisconnectFailed = false;
                if (!st.Connected) _ringing = false;
                _spp.SetTarget(addr, st.Connected);
                Render();
            }
            catch (Exception) { }
            finally
            {
                _pollBusy = false;
            }
        }

        void OnSppChanged(BudsSppState sppState, BudsStatus status)
        {
            if (_disposed) return;
            try
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_disposed) return;
                    _sppState = sppState;
                    _status = status;
                    if (sppState != BudsSppState.Connected) _ringing = false;
                    Render();
                    if (_panel?.Popup.IsOpen == true)
                        _panel.Update(_sppState, _status, _ringing);
                }));
            }
            catch (Exception) { }
        }

        void OnLeftClick()
        {
            if (_disposed) return;
            if (!TryConfiguredDevice(out _, out _))
            {
                _openSettings();
                return;
            }
            if (_actionBusy) return;
            if (_audioConnected)
                TogglePanel();
            else
                _ = ConnectAsync();
        }

        void TogglePanel()
        {
            if (_panel?.Popup.IsOpen == true)
            {
                _panel.Popup.IsOpen = false;
                return;
            }
            OpenPanel();
        }

        void OpenPanel()
        {
            if (_disposed || !TryConfiguredDevice(out _, out string name)) return;
            if (_panel?.Popup != null) _panel.Popup.IsOpen = false;
            _panel = new BudsPanel(
                this,
                S.Settings.Edge,
                name,
                S.Settings.BudsAdaptiveExperimental,
                _sppState,
                _status,
                _ringing,
                mode => _ = _spp.SendAsync(BudsCommands.SetNoiseControl(mode)),
                ring =>
                {
                    _ringing = ring;
                    _ = _spp.SendAsync(ring ? BudsCommands.FindStart() : BudsCommands.FindStop());
                    _panel?.Update(_sppState, _status, _ringing);
                },
                () =>
                {
                    if (_panel?.Popup != null) _panel.Popup.IsOpen = false;
                    _ = DisconnectAsync();
                });
            _panel.Popup.IsOpen = true;
        }

        async Task ConnectAsync()
        {
            if (_disposed || _actionBusy) return;
            if (!TryConfiguredDevice(out ulong addr, out string name))
            {
                _openSettings();
                return;
            }
            _actionBusy = true;
            Render();
            try
            {
                await Task.Run(() => _audio.Connect(addr, name));
                await Task.Delay(1200);
            }
            catch (Exception) { }
            finally
            {
                _actionBusy = false;
                _nextPoll = DateTime.MinValue;
            }
            await PollAsync();
        }

        async Task DisconnectAsync()
        {
            if (_disposed || _actionBusy) return;
            if (!TryConfiguredDevice(out ulong addr, out string name)) return;
            _actionBusy = true;
            _disconnecting = true;
            _lastDisconnectFailed = false;
            _ringing = false;
            if (_panel?.Popup != null) _panel.Popup.IsOpen = false;
            _spp.SetTarget(addr, false); // SPP soketini önce kapat
            Render();
            try
            {
                await Task.Delay(200);
                bool ok = await Task.Run(() => _audio.Disconnect(addr, name));
                await Task.Delay(400);
                _lastDisconnectFailed = !ok;
            }
            catch (Exception) { }
            finally
            {
                _actionBusy = false;
                _disconnecting = false;
                _nextPoll = DateTime.MinValue;
            }
            await PollAsync();
        }

        bool TryConfiguredDevice(out ulong addr, out string name)
        {
            name = S.Settings.BudsName ?? "";
            if (BudsAddress.TryParse(S.Settings.BudsAddress, out addr) && addr != 0)
                return true;
            addr = 0;
            return false;
        }

        void Render()
        {
            bool configured = TryConfiguredDevice(out _, out string name);
            string text = _disconnecting
                ? "Kesiliyor…"
                : _lastDisconnectFailed && _audioConnected
                    ? "Kesilemedi"
                    : BudsStatusFormat.TileStateText(configured, _audioFound, _actionBusy, _audioConnected, _sppState, _status);
            _state.Text = text;

            if (!configured)
            {
                _dot.Fill = T.FgDim;
                _state.Foreground = T.FgDim;
                ToolTip = "Galaxy Buds: aygıt seçilmedi. Tıkla: ayarlar";
                return;
            }

            if (_actionBusy)
            {
                _dot.Fill = Theme.Orange;
                _state.Foreground = T.FgDim;
                ToolTip = $"{(string.IsNullOrWhiteSpace(name) ? "Galaxy Buds" : name)}: işlem yapılıyor…";
                return;
            }

            _dot.Fill = _audioConnected ? Theme.Green : T.FgDim;
            _state.Foreground = T.FgDim; // "Resmi uygulama bağlı" da dahil gri, hata rengi değil
            string label = string.IsNullOrWhiteSpace(name) ? "Galaxy Buds" : name;
            ToolTip = !_audioFound
                ? $"{label}: ses aygıtı bulunamadı"
                : _lastDisconnectFailed && _audioConnected
                    ? $"{label}: bağlantı kesilemedi"
                    : !_audioConnected
                        ? $"{label}: Bağlı değil. Tıkla: bağlan"
                        : $"{label}: {text}. Tıkla: denetim paneli";
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _spp.Changed -= OnSppChanged;
            Loaded -= OnLoaded;
            Dispatcher.ShutdownStarted -= OnShutdownStarted;
            if (_ownerWindow != null) _ownerWindow.Closed -= OnOwnerClosed;
            if (_panel?.Popup != null) _panel.Popup.IsOpen = false;
            _spp.Dispose();
        }
    }
}
