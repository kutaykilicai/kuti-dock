using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace KutiDock.Tiles;

internal sealed class VolumeTile : Tile
{
	private readonly TextBlock _pct;

	private readonly Slider _slider;

	private readonly Path _icon;

	private bool _updating;

	private Popup _popup;

	public override string Id => "volume";

	public VolumeTile(Services s, Theme t)
		: base(s, t)
	{
		base.Width = 170.0 * K;
		_icon = Ui.Glyph("M1,7H5L11,2V18L5,13H1Z M13.5,5.5A6,6 0 0 1 13.5,14.5L12.6,13.3A4.5,4.5 0 0 0 12.6,6.7Z M16,2.8A10,10 0 0 1 16,17.2L15.1,16A8.5,8.5 0 0 0 15.1,4Z", t.FgDim, 12.0 * K);
		Border border = new Border
		{
			Child = _icon,
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent,
			Padding = new Thickness(0.0, 0.0, 6.0 * K, 0.0)
		};
		border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			S.Audio.ToggleMute();
			Refresh();
			e.Handled = true;
		};
		TextBlock textBlock = Txt("Ses", 11.0, dim: false, FontWeights.SemiBold);
		_pct = Txt("", 10.0, dim: true);
		_pct.HorizontalAlignment = HorizontalAlignment.Right;
		DockPanel dockPanel = new DockPanel();
		DockPanel.SetDock(_pct, Dock.Right);
		dockPanel.Children.Add(_pct);
		Border border2 = new Border
		{
			Child = Ui.Glyph("M2,9L8,3L14,9L12.6,10.4L8,5.8L3.4,10.4Z", t.FgDim, 8.0 * K),
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent,
			Padding = new Thickness(6.0 * K, 0.0, 6.0 * K, 0.0),
			ToolTip = "Ses çıkış aygıtı"
		};
		border2.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			ShowDevices();
			e.Handled = true;
		};
		DockPanel.SetDock(border2, Dock.Right);
		dockPanel.Children.Add(border2);
		dockPanel.Children.Add(Tile.Row(border, textBlock));
		_slider = new Slider
		{
			Minimum = 0.0,
			Maximum = 100.0,
			Margin = new Thickness(0.0, 2.0 * K, 0.0, 0.0),
			Style = PillSlider(t),
			Height = 14.0 * K
		};
		_slider.ValueChanged += delegate(object _, RoutedPropertyChangedEventArgs<double> e)
		{
			if (!_updating)
			{
				S.Audio.SetLevel((float)(e.NewValue / 100.0));
				_pct.Text = $"%{e.NewValue:0}";
			}
		};
		Child = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Children = 
			{
				(UIElement)dockPanel,
				(UIElement)_slider
			}
		};
		base.MouseRightButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			ShowDevices();
			e.Handled = true;
		};
		base.MouseWheel += delegate(object _, MouseWheelEventArgs e)
		{
			_slider.Value = Math.Clamp(_slider.Value + (double)((e.Delta > 0) ? 2 : (-2)), 0.0, 100.0);
			e.Handled = true;
		};
		Refresh();
	}

	private void ShowDevices()
	{
		StackPanel p = new StackPanel();
		Section("Ses çıkışı", S.Audio.Outputs(), input: false);
		Section("Ses girişi", S.Audio.Inputs(), input: true);
		p.Children.Add(Pop.Link("Ses ayarları", delegate
		{
			_popup.IsOpen = false;
			Tile.Run("ms-settings:sound");
		}));
		if (_popup != null)
		{
			_popup.IsOpen = false;
		}
		_popup = Pop.Make(this, p, S.Settings.Edge);
		_popup.IsOpen = true;
		void Section(string title, List<CoreAudio.Device> list, bool input)
		{
			DockPanel dockPanel = new DockPanel
			{
				Margin = new Thickness(0.0, (p.Children.Count != 0) ? 14 : 0, 0.0, 0.0)
			};
			if (input)
			{
				(float, bool)? tuple = S.Audio.Read(input: true);
				if (tuple.HasValue)
				{
					(float level, bool muted) mic = tuple.GetValueOrDefault();
					Border border = Pop.Link(mic.muted ? "Mikrofonu aç" : "Mikrofonu sessize al", delegate
					{
						S.Audio.SetMute(!mic.muted, input: true);
						_popup.IsOpen = false;
					});
					border.Margin = new Thickness(8.0, 2.0, 0.0, 0.0);
					DockPanel.SetDock(border, Dock.Right);
					dockPanel.Children.Add(border);
				}
			}
			dockPanel.Children.Add(Ui.Text(title, 15.0, Brushes.White, FontWeights.SemiBold));
			p.Children.Add(dockPanel);
			if (list.Count == 0)
			{
				p.Children.Add(Ui.Text("Aygıt bulunamadı", 12.0, Theme.B("#99F5F5F7")));
			}
			foreach (CoreAudio.Device item in list)
			{
				DockPanel dockPanel2 = new DockPanel
				{
					Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
					Background = Brushes.Transparent,
					Cursor = Cursors.Hand
				};
				TextBlock textBlock = Ui.Text(item.IsDefault ? "✓" : "", 12.0, Theme.Accent, FontWeights.SemiBold);
				textBlock.Width = 18.0;
				DockPanel.SetDock(textBlock, Dock.Left);
				dockPanel2.Children.Add(textBlock);
				dockPanel2.Children.Add(Ui.Text(item.Name, 12.0, Brushes.White, item.IsDefault ? FontWeights.SemiBold : FontWeights.Normal, 280.0));
				string id = item.Id;
				dockPanel2.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					_popup.IsOpen = false;
					if (!S.Audio.SetDefault(id))
					{
						Tile.Run("ms-settings:sound");
					}
					Refresh();
					e.Handled = true;
				};
				p.Children.Add(dockPanel2);
			}
		}
	}

	public override void Refresh()
	{
		if (!_slider.IsMouseCaptureWithin)
		{
			(float, bool)? tuple = S.Audio.Read();
			if (!tuple.HasValue)
			{
				_pct.Text = "—";
				return;
			}
			_updating = true;
			_slider.Value = Math.Round(tuple.Value.Item1 * 100f);
			_updating = false;
			_pct.Text = (tuple.Value.Item2 ? "Sessiz" : $"%{_slider.Value:0}");
			_icon.Fill = (tuple.Value.Item2 ? Theme.Red : T.FgDim);
		}
	}

	private static Style PillSlider(Theme t)
	{
		return (Style)XamlReader.Parse($"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>\n  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>\n    <Grid>\n      <Border CornerRadius='7' Background='{((SolidColorBrush)t.Track).Color}'/>\n      <Track x:Name='PART_Track'>\n        <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>\n          <RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border CornerRadius='7,0,0,7' Background='#0A84FF'/></ControlTemplate></RepeatButton.Template>\n        </RepeatButton></Track.DecreaseRepeatButton>\n        <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>\n          <RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>\n        </RepeatButton></Track.IncreaseRepeatButton>\n        <Track.Thumb><Thumb Width='14'><Thumb.Template><ControlTemplate TargetType='Thumb'>\n          <Ellipse Fill='White' Width='14' Height='14'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>\n      </Track>\n    </Grid>\n  </ControlTemplate></Setter.Value></Setter>\n  <Setter Property='IsMoveToPointEnabled' Value='True'/>\n</Style>");
	}
}
