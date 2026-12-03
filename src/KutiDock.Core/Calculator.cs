using System;
using System.Globalization;

namespace KutiDock.Core;

public static class Calculator
{
	private ref struct Parser
	{
		private readonly string _s;

		private int _pos;

		private int _depth;

		public Parser(string s)
		{
			_s = s;
			_pos = 0;
			_depth = 0;
		}

		public double ParseAll()
		{
			double result = ParseExpr();
			SkipWs();
			if (_pos < _s.Length)
			{
				throw new FormatException($"Beklenmeyen karakter: '{_s[_pos]}'");
			}
			return result;
		}

		private double ParseExpr()
		{
			Enter();
			try
			{
				double num = ParseTerm();
				while (true)
				{
					SkipWs();
					if (_pos >= _s.Length)
					{
						break;
					}
					char c = _s[_pos];
					if ((c != '+' && c != '-') || 1 == 0)
					{
						break;
					}
					_pos++;
					double num2 = ParseTerm();
					num = ((c == '+') ? (num + num2) : (num - num2));
				}
				return num;
			}
			finally
			{
				_depth--;
			}
		}

		private double ParseTerm()
		{
			double num = ParseUnary();
			while (true)
			{
				SkipWs();
				if (_pos >= _s.Length)
				{
					break;
				}
				char c = _s[_pos];
				if ((c != '%' && c != '*' && c != '/') || 1 == 0)
				{
					break;
				}
				_pos++;
				double num2 = ParseUnary();
				bool flag = ((c == '%' || c == '/') ? true : false);
				if (flag && num2 == 0.0)
				{
					throw new FormatException("Sıfıra bölme");
				}
				num = c switch
				{
					'*' => num * num2, 
					'/' => num / num2, 
					_ => num % num2, 
				};
			}
			return num;
		}

		private double ParseUnary()
		{
			Enter();
			try
			{
				SkipWs();
				bool flag = _pos < _s.Length;
				if (flag)
				{
					char c = _s[_pos];
					bool flag2 = ((c == '+' || c == '-') ? true : false);
					flag = flag2;
				}
				if (flag)
				{
					char num = _s[_pos++];
					double num2 = ParseUnary();
					return (num == '-') ? (0.0 - num2) : num2;
				}
				return ParsePower();
			}
			finally
			{
				_depth--;
			}
		}

		private double ParsePower()
		{
			double num = ParsePrimary();
			SkipWs();
			if (_pos < _s.Length && _s[_pos] == '^')
			{
				_pos++;
				double y = ParseUnary();
				return Math.Pow(num, y);
			}
			return num;
		}

		private double ParsePrimary()
		{
			Enter();
			try
			{
				SkipWs();
				if (_pos >= _s.Length)
				{
					throw new FormatException("Beklenmeyen ifade sonu");
				}
				char c = _s[_pos];
				if (c == '(')
				{
					_pos++;
					double result = ParseExpr();
					SkipWs();
					if (_pos >= _s.Length || _s[_pos] != ')')
					{
						throw new FormatException("Kapanış parantezi eksik");
					}
					_pos++;
					return result;
				}
				bool flag = char.IsDigit(c);
				if (!flag)
				{
					bool flag2 = ((c == ',' || c == '.') ? true : false);
					flag = flag2;
				}
				if (flag)
				{
					return ParseNumber();
				}
				if (char.IsLetter(c))
				{
					return ParseIdentOrCall();
				}
				throw new FormatException($"Geçersiz simge: '{c}'");
			}
			finally
			{
				_depth--;
			}
		}

		private double ParseNumber()
		{
			int pos = _pos;
			bool flag = false;
			bool flag2;
			while (_pos < _s.Length)
			{
				char c = _s[_pos];
				if (char.IsDigit(c))
				{
					_pos++;
					continue;
				}
				flag2 = ((c == ',' || c == '.') ? true : false);
				if (!flag2 || flag)
				{
					break;
				}
				flag = true;
				_pos++;
			}
			flag2 = _pos < _s.Length;
			if (flag2)
			{
				char c2 = _s[_pos];
				bool flag3 = ((c2 == 'E' || c2 == 'e') ? true : false);
				flag2 = flag3;
			}
			bool flag4 = flag2;
			if (flag4)
			{
				bool flag3 = _pos + 1 < _s.Length;
				if (flag3)
				{
					bool flag5 = char.IsDigit(_s[_pos + 1]);
					if (!flag5)
					{
						char c2 = _s[_pos + 1];
						bool flag6 = ((c2 == '+' || c2 == '-') ? true : false);
						flag5 = flag6;
					}
					flag3 = flag5;
				}
				flag4 = flag3;
			}
			if (flag4)
			{
				_pos++;
				flag4 = _pos < _s.Length;
				if (flag4)
				{
					char c2 = _s[_pos];
					flag2 = ((c2 == '+' || c2 == '-') ? true : false);
					flag4 = flag2;
				}
				if (flag4)
				{
					_pos++;
				}
				while (_pos < _s.Length && char.IsDigit(_s[_pos]))
				{
					_pos++;
				}
			}
			string s = _s;
			int num = pos;
			string text = s.Substring(num, _pos - num).Replace(',', '.');
			if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				throw new FormatException("Geçersiz sayı: '" + text + "'");
			}
			return result;
		}

		private double ParseIdentOrCall()
		{
			int pos = _pos;
			while (_pos < _s.Length && (char.IsLetterOrDigit(_s[_pos]) || _s[_pos] == '_'))
			{
				_pos++;
			}
			string s = _s;
			int num = pos;
			string text = s.Substring(num, _pos - num).ToLowerInvariant();
			SkipWs();
			if (_pos < _s.Length && _s[_pos] == '(')
			{
				_pos++;
				double num2 = ParseExpr();
				SkipWs();
				if (_pos >= _s.Length || _s[_pos] != ')')
				{
					throw new FormatException("'" + text + "' fonksiyonunda parantez eksik");
				}
				_pos++;
				switch (text)
				{
				case "sin":
					return Math.Sin(num2);
				case "cos":
					return Math.Cos(num2);
				case "tan":
					return Math.Tan(num2);
				case "sqrt":
					if (!(num2 < 0.0))
					{
						return Math.Sqrt(num2);
					}
					throw new FormatException("Negatif karekök");
				case "abs":
					return Math.Abs(num2);
				case "log":
					if (!(num2 <= 0.0))
					{
						return Math.Log10(num2);
					}
					throw new FormatException("Geçersiz logaritma");
				case "ln":
					if (!(num2 <= 0.0))
					{
						return Math.Log(num2);
					}
					throw new FormatException("Geçersiz logaritma");
				case "round":
					return Math.Round(num2);
				case "floor":
					return Math.Floor(num2);
				case "ceil":
					return Math.Ceiling(num2);
				default:
					throw new FormatException("Bilinmeyen fonksiyon: '" + text + "'");
				}
			}
			if (!(text == "pi"))
			{
				if (text == "e")
				{
					return Math.E;
				}
				throw new FormatException("Bilinmeyen sabit: '" + text + "'");
			}
			return Math.PI;
		}

		private void SkipWs()
		{
			while (_pos < _s.Length && char.IsWhiteSpace(_s[_pos]))
			{
				_pos++;
			}
		}

		private void Enter()
		{
			if (++_depth > 64)
			{
				throw new FormatException("İfade çok karmaşık");
			}
		}
	}

	public const int MaxExpressionLength = 512;

	private const int MaxDepth = 64;

	public static CalcResult Evaluate(string? expression)
	{
		if (string.IsNullOrWhiteSpace(expression))
		{
			return new CalcResult(Ok: false, 0.0, "", "İfade boş");
		}
		string text = expression.Trim();
		if (text.Length > 512)
		{
			return new CalcResult(Ok: false, 0.0, "", "İfade çok uzun");
		}
		try
		{
			double num = new Parser(text).ParseAll();
			if (double.IsNaN(num) || double.IsInfinity(num))
			{
				return new CalcResult(Ok: false, 0.0, "", "Tanımsız sonuç");
			}
			return new CalcResult(Ok: true, num, FormatValue(num));
		}
		catch (FormatException ex)
		{
			return new CalcResult(Ok: false, 0.0, "", ex.Message);
		}
	}

	public static CalcResult? TryEvaluateInline(string? query)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return null;
		}
		string text = query.Trim();
		if ((text.Contains('\\') || text.Contains('/')) && (text.Contains(':') || text.Contains('\\')))
		{
			return null;
		}
		bool flag = false;
		string text2 = text;
		for (int i = 0; i < text2.Length; i++)
		{
			bool flag2;
			switch (text2[i])
			{
			case '%':
			case '(':
			case '*':
			case '+':
			case '-':
			case '/':
			case '^':
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (flag2)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return null;
		}
		CalcResult calcResult = Evaluate(text);
		if (!calcResult.Ok)
		{
			return null;
		}
		return calcResult;
	}

	public static string FormatValue(double value)
	{
		if (Math.Abs(value) < 1E-12)
		{
			value = 0.0;
		}
		double num = Math.Round(value, 12);
		if (Math.Abs(value - num) < 1E-12)
		{
			value = num;
		}
		return value.ToString("G12", CultureInfo.InvariantCulture);
	}
}
