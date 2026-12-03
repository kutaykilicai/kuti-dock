using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock;

internal sealed class AiBalanceService
{
	private static readonly string KeyFile = Path.Combine(Services.DataDir, "api-anahtarlari.dat");

	private static readonly string ImportFile = Path.Combine(Services.DataDir, "api-anahtarlari.yeni.json");

	private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("KutiDock.ApiAnahtarlari.v1");

	private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
	{
		UseCookies = false
	})
	{
		Timeout = TimeSpan.FromSeconds(20.0)
	};

	private readonly Dictionary<AiProvider, AiBalance> _last = new Dictionary<AiProvider, AiBalance>();

	private Dictionary<string, string> _keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private DateTimeOffset _at = DateTimeOffset.MinValue;

	private int _busy;

	public event Action Changed;

	public AiBalanceService()
	{
		_keys = Load();
		ImportPlain();
	}

	public bool HasKey(AiProvider p)
	{
		string text = AiBalances.KeyName(p);
		if (text != null)
		{
			return _keys.ContainsKey(text);
		}
		return false;
	}

	public AiBalance Get(AiProvider p)
	{
		lock (_last)
		{
			AiBalance value;
			return _last.TryGetValue(p, out value) ? value : null;
		}
	}

	public void SetKeys(IDictionary<string, string> incoming)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(_keys, StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, string> item in incoming)
		{
			string text = item.Value?.Trim();
			if (!string.IsNullOrEmpty(text))
			{
				if (text == "-")
				{
					dictionary.Remove(item.Key);
				}
				else
				{
					dictionary[item.Key] = text;
				}
			}
		}
		_keys = dictionary;
		Save(dictionary);
		Log("anahtarlar güncellendi (" + string.Join(", ", dictionary.Keys) + ")");
		Refresh(force: true);
	}

	public async Task Refresh(bool force)
	{
		DateTimeOffset now = DateTimeOffset.Now;
		if (now - _at < (force ? AiBalances.PanelMinGap : AiBalances.RefreshEvery) || Interlocked.Exchange(ref _busy, 1) == 1)
		{
			return;
		}
		_at = now;
		try
		{
			await Task.WhenAll(Fetch(AiProvider.AllModels), Fetch(AiProvider.OpenRouter), Fetch(AiProvider.Kimi));
			Set(new AiBalance(AiProvider.Gemini, null, null, "Resmi API yok · 5 saatte bir yenilenir, haftalık limit var"));
		}
		finally
		{
			Interlocked.Exchange(ref _busy, 0);
			this.Changed?.Invoke();
		}
	}

	private async Task Fetch(AiProvider p)
	{
		string name = AiBalances.Name(p);
		if (!_keys.TryGetValue(AiBalances.KeyName(p), out var key))
		{
			Set(new AiBalance(p, null, null, "API anahtarı yok"));
			return;
		}
		try
		{
			string note = null;
			double? value;
			switch (p)
			{
			case AiProvider.Kimi:
				value = AiBalances.ParseKimi(await GetOk("https://api.moonshot.ai/v1/users/me/balance", key, name));
				break;
			case AiProvider.AllModels:
				value = AiBalances.ParseAllModels(await GetOk("https://api.allmodels.io/account/balance", key, name));
				break;
			default:
				var (httpStatusCode, json) = await Get("https://openrouter.ai/api/v1/credits", key);
				if (httpStatusCode == HttpStatusCode.OK)
				{
					value = AiBalances.ParseOpenRouterCredits(json);
					break;
				}
				if ((httpStatusCode != HttpStatusCode.Unauthorized && httpStatusCode != HttpStatusCode.Forbidden) || 1 == 0)
				{
					throw new HttpRequestException($"{name}: HTTP {httpStatusCode}");
				}
				var (httpStatusCode2, json2) = await Get("https://openrouter.ai/api/v1/key", key);
				if (httpStatusCode2 != HttpStatusCode.OK)
				{
					throw new HttpRequestException($"{name}: HTTP {httpStatusCode2}");
				}
				value = AiBalances.ParseOpenRouterKey(json2);
				note = ((!value.HasValue) ? "toplam bakiye için yönetim (management) anahtarı gerekli" : "anahtar limiti");
				break;
			}
			Set(new AiBalance(p, value, DateTimeOffset.Now, (!value.HasValue && note == null) ? "yanıtta bakiye yok" : note));
			Log(name + ": güncellendi");
		}
		catch (Exception ex)
		{
			AiBalance aiBalance = Get(p);
			Set(new AiBalance(p, aiBalance?.Value, aiBalance?.UpdatedAt, "güncellenemedi"));
			Log($"{name}: güncellenemedi ({ex.GetType().Name}{((ex is HttpRequestException ex2) ? (": " + ex2.Message) : "")})");
		}
	}

	private static async Task<(HttpStatusCode, string)> Get(string url, string key)
	{
		using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
		req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
		using HttpResponseMessage res = await Http.SendAsync(req);
		HttpStatusCode statusCode = res.StatusCode;
		return (statusCode, await res.Content.ReadAsStringAsync());
	}

	private static async Task<string> GetOk(string url, string key, string name)
	{
		var (httpStatusCode, result) = await Get(url, key);
		if (httpStatusCode != HttpStatusCode.OK)
		{
			throw new HttpRequestException($"{name}: HTTP {httpStatusCode}");
		}
		return result;
	}

	private void Set(AiBalance b)
	{
		lock (_last)
		{
			_last[b.Provider] = b;
		}
	}

	private static Dictionary<string, string> Load()
	{
		try
		{
			if (File.Exists(KeyFile))
			{
				return AiBalances.ParseKeys(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), Entropy, DataProtectionScope.CurrentUser)));
			}
		}
		catch (Exception ex)
		{
			Log("anahtar dosyası okunamadı (" + ex.GetType().Name + ")");
		}
		return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	}

	private static void Save(Dictionary<string, string> keys)
	{
		Directory.CreateDirectory(Services.DataDir);
		string text = KeyFile + ".tmp";
		File.WriteAllBytes(text, ProtectedData.Protect(Encoding.UTF8.GetBytes(AiBalances.SerializeKeys(keys)), Entropy, DataProtectionScope.CurrentUser));
		File.Move(text, KeyFile, overwrite: true);
	}

	private void ImportPlain()
	{
		if (!File.Exists(ImportFile))
		{
			return;
		}
		try
		{
			Dictionary<string, string> dictionary = AiBalances.ParseKeys(File.ReadAllText(ImportFile));
			_keys = AiBalances.Merge(_keys, dictionary);
			Save(_keys);
			Log("anahtarlar içe aktarıldı (" + string.Join(", ", dictionary.Keys) + ")");
		}
		catch (Exception ex)
		{
			Log("içe aktarma başarısız (" + ex.GetType().Name + ")");
		}
		finally
		{
			try
			{
				long length = new FileInfo(ImportFile).Length;
				File.WriteAllBytes(ImportFile, new byte[length]);
				File.Delete(ImportFile);
			}
			catch (Exception)
			{
			}
		}
	}

	private static void Log(string msg)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} AI bakiye: {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}
}
