using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class ClockTile : Tile
{
	private readonly TextBlock _day;

	private readonly TextBlock _date;

	private readonly TextBlock _time;

	private readonly TextBlock _ampm;

	private readonly TextBlock _weather;

	private readonly TextBlock _full;

	public override string Id => "clock";

	public ClockTile(Services s, Theme t)
		: base(s, t)
	{
		_day = Txt("", 10.0, dim: false, FontWeights.SemiBold);
		_day.Foreground = Theme.Red;
		_date = Txt("", 15.0, dim: false, FontWeights.SemiBold);
		_time = Txt("", 16.0, dim: false, FontWeights.SemiBold);
		_ampm = Txt("", 9.0, dim: true, FontWeights.SemiBold);
		_ampm.Margin = new Thickness(2.0 * K, 3.0 * K, 0.0, 0.0);
		_weather = Txt("", 10.0, dim: true);
		_weather.HorizontalAlignment = HorizontalAlignment.Right;
		StackPanel stackPanel = Tile.Col(_day, _date);
		stackPanel.Margin = new Thickness(0.0, 0.0, 16.0 * K, 0.0);
		StackPanel stackPanel2 = Tile.Row(_time, _ampm);
		stackPanel2.HorizontalAlignment = HorizontalAlignment.Right;
		StackPanel stackPanel3 = Tile.Col(stackPanel2, _weather);
		_full = Txt("", 9.0, dim: true);
		_full.HorizontalAlignment = HorizontalAlignment.Center;
		Child = Tile.Col(Tile.Row(stackPanel, stackPanel3), _full);
		OnClick(delegate
		{
			Native.PressKeys(91, 78);
		});
		Refresh();
	}

	public override void Refresh()
	{
		DateTime now = DateTime.Now;
		_day.Text = now.ToString("dddd", Format.Tr).ToUpper(Format.Tr);
		_date.Text = now.ToString("d MMM", Format.Tr);
		_full.Text = now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
		if (S.Settings.Use24Hour)
		{
			_time.Text = now.ToString("HH:mm");
			_ampm.Text = "";
		}
		else
		{
			_time.Text = now.ToString("h:mm");
			_ampm.Text = now.ToString("tt", CultureInfo.InvariantCulture);
		}
		WeatherNow weather = S.Weather;
		if ((object)weather != null)
		{
			var (value, value2) = Weather.Describe(weather.Code, weather.IsDay);
			_weather.Text = $"{value} {Math.Round(weather.TempC)}°";
			base.ToolTip = $"{S.Settings.City}: {value2}, {Math.Round(weather.TempC)}° (en yüksek {Math.Round(weather.MaxC)}°, en düşük {Math.Round(weather.MinC)}°)";
		}
	}
}
