using System;
using System.Text.Json;

namespace KutiDock.Core;

public static class Weather
{
	public static string Url(double lat, double lon)
	{
		return FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=1");
	}

	public static WeatherNow Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement property = jsonDocument.RootElement.GetProperty("current");
		JsonElement property2 = jsonDocument.RootElement.GetProperty("daily");
		JsonElement value;
		return new WeatherNow(property.GetProperty("temperature_2m").GetDouble(), property.GetProperty("weather_code").GetInt32(), property.TryGetProperty("is_day", out value) && value.GetInt32() == 1, property2.GetProperty("temperature_2m_max")[0].GetDouble(), property2.GetProperty("temperature_2m_min")[0].GetDouble());
	}

	public static (string Glyph, string Text) Describe(int code, bool isDay)
	{
		if (code <= 77)
		{
			if (code <= 67)
			{
				if (code <= 57)
				{
					if (code >= 51)
					{
						return (Glyph: "\ud83c\udf26", Text: "Çiseleme");
					}
					switch (code)
					{
					case 0:
						return (Glyph: isDay ? "☀" : "☾", Text: "Açık");
					case 1:
					case 2:
						return (Glyph: isDay ? "⛅" : "☁", Text: "Parçalı bulutlu");
					case 3:
						return (Glyph: "☁", Text: "Kapalı");
					case 45:
					case 48:
						return (Glyph: "\ud83c\udf2b", Text: "Sisli");
					}
				}
				else if (code >= 61)
				{
					return (Glyph: "\ud83c\udf27", Text: "Yağmurlu");
				}
			}
			else if (code >= 71)
			{
				return (Glyph: "❄", Text: "Karlı");
			}
		}
		else if (code <= 82)
		{
			if (code >= 80)
			{
				return (Glyph: "\ud83c\udf27", Text: "Sağanak");
			}
		}
		else
		{
			if (code >= 95)
			{
				return (Glyph: "⛈", Text: "Fırtına");
			}
			if ((uint)(code - 85) <= 1u)
			{
				return (Glyph: "\ud83c\udf28", Text: "Kar sağanağı");
			}
		}
		return (Glyph: "•", Text: "—");
	}
}
