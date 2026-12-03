using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock;

internal sealed class CursorAccount
{
	private static readonly string TokenFile = Path.Combine(Services.DataDir, "cursor-oturum.bin");

	private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("KutayDock.CursorOturum.v1");

	private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
	{
		UseCookies = false,
		AllowAutoRedirect = false
	})
	{
		Timeout = TimeSpan.FromSeconds(20.0)
	};

	private string _token;

	private CancellationTokenSource _login;

	private int _busy;

	private DateTimeOffset _sandTried = DateTimeOffset.MinValue;

	public bool SignedIn => _token != null;

	public bool LoggingIn => _login != null;

	public bool NeedsRelogin { get; private set; }

	public SandUsage Sand { get; private set; }

	public DateTimeOffset? SandAt { get; private set; }

	public UsageSummary Summary { get; private set; }

	public DateTimeOffset? SummaryAt { get; private set; }

	public event Action Changed;

	public CursorAccount()
	{
		try
		{
			if (File.Exists(TokenFile))
			{
				_token = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(TokenFile), Entropy, DataProtectionScope.CurrentUser));
			}
		}
		catch (Exception)
		{
			_token = null;
		}
	}

	public async Task<string> LoginAsync()
	{
		if (_login != null)
		{
			return "Giriş zaten bekliyor; tarayıcıda onayla.";
		}
		CancellationTokenSource cts = (_login = new CancellationTokenSource(TimeSpan.FromMinutes(15.0)));
		this.Changed?.Invoke();
		try
		{
			string verifier = CursorApi.NewVerifier();
			Guid uuid = Guid.NewGuid();
			Process.Start(new ProcessStartInfo(CursorApi.LoginUrl(CursorApi.Challenge(verifier), uuid))
			{
				UseShellExecute = true
			});
			int errors = 0;
			bool flag = default(bool);
			while (!cts.IsCancellationRequested)
			{
				await Task.Delay(2000, cts.Token);
				string json;
				try
				{
					using (HttpResponseMessage res = await Http.GetAsync(CursorApi.PollUrl(uuid, verifier), cts.Token))
					{
						if (res.StatusCode == HttpStatusCode.NotFound)
						{
							errors = 0;
							continue;
						}
						if (res.StatusCode == HttpStatusCode.Forbidden)
						{
							Trace("giriş: poll 403 (Cursor girişi reddetti)");
							return "Cursor girişi reddetti (hesap/ekip politikası).";
						}
						if (!res.IsSuccessStatusCode)
						{
							Trace($"giriş: poll HTTP {res.StatusCode}");
							int num = errors + 1;
							errors = num;
							if (num >= 3)
							{
								return $"Giriş başarısız (HTTP {res.StatusCode}). Tekrar dene.";
							}
							continue;
						}
						json = await res.Content.ReadAsStringAsync(cts.Token);
					}
					goto IL_03c3;
				}
				catch (Exception ex) when (((Func<bool>)delegate
				{
					// Could not convert BlockContainer to single expression
					flag = !cts.IsCancellationRequested;
					if (flag)
					{
						flag = ((ex is HttpRequestException || ex is TaskCanceledException) ? true : false);
					}
					return flag;
				}).Invoke())
				{
					Trace("giriş: poll ağ hatası " + ex.GetType().Name);
					int num = errors + 1;
					errors = num;
					if (num >= 3)
					{
						return "Giriş başarısız (ağ hatası). Tekrar dene.";
					}
				}
				continue;
				IL_03c3:
				string text = CursorApi.ParsePoll(json);
				if (text == null)
				{
					Trace("giriş: poll 200 ama belirteç yok; alanlar: " + CursorApi.Shape(json));
					continue;
				}
				Save(text);
				Trace("giriş: belirteç alındı ve DPAPI ile kaydedildi");
				RefreshSand(force: true);
				return "Giriş tamam.";
			}
			return "Giriş zaman aşımına uğradı (15 dk). Tekrar dene.";
		}
		catch (OperationCanceledException)
		{
			return "Giriş iptal edildi ya da zaman aşımına uğradı.";
		}
		catch (Exception ex3)
		{
			Trace("giriş: hata " + ex3.GetType().Name);
			return "Giriş başarısız. Tekrar dene.";
		}
		finally
		{
			_login = null;
			this.Changed?.Invoke();
		}
	}

	public void CancelLogin()
	{
		_login?.Cancel();
	}

	public void Logout()
	{
		CancelLogin();
		_token = null;
		Sand = null;
		SandAt = null;
		Summary = null;
		SummaryAt = null;
		NeedsRelogin = false;
		_sandTried = DateTimeOffset.MinValue;
		try
		{
			if (File.Exists(TokenFile))
			{
				File.Delete(TokenFile);
			}
		}
		catch (Exception)
		{
		}
		this.Changed?.Invoke();
	}

	private void Save(string token)
	{
		_token = token;
		NeedsRelogin = false;
		_sandTried = DateTimeOffset.MinValue;
		SummaryAt = null;
		Directory.CreateDirectory(Services.DataDir);
		File.WriteAllBytes(TokenFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(token), Entropy, DataProtectionScope.CurrentUser));
		this.Changed?.Invoke();
	}

	public async Task RefreshSand(bool force = false)
	{
		if (!SignedIn || NeedsRelogin || (!force && DateTimeOffset.Now - _sandTried < TimeSpan.FromMinutes(5.0)))
		{
			return;
		}
		_sandTried = DateTimeOffset.Now;
		string text = await Request("https://cursor.com/api/dashboard/get-sand-usage-status", post: true);
		if (text != null)
		{
			SandUsage sandUsage = CursorApi.ParseSand(text);
			if ((object)sandUsage != null)
			{
				Sand = sandUsage;
				SandAt = DateTimeOffset.Now;
				Trace($"sand: enabled={sandUsage.Enabled} yüzde={(sandUsage.Percent.HasValue ? "var" : "yok")} sıfırlanma={(sandUsage.ResetsAt.HasValue ? "var" : "yok")}");
			}
		}
		this.Changed?.Invoke();
	}

	public async Task RefreshSummary()
	{
		if (!SignedIn || NeedsRelogin)
		{
			return;
		}
		DateTimeOffset? summaryAt = SummaryAt;
		if (summaryAt.HasValue)
		{
			DateTimeOffset valueOrDefault = summaryAt.GetValueOrDefault();
			if (DateTimeOffset.Now - valueOrDefault < TimeSpan.FromMinutes(1.0))
			{
				return;
			}
		}
		SummaryAt = DateTimeOffset.Now;
		string text = await Request("https://cursor.com/api/usage-summary", post: false);
		if (text != null)
		{
			UsageSummary usageSummary = CursorApi.ParseSummary(text);
			if ((object)usageSummary != null)
			{
				Summary = usageSummary;
			}
		}
		this.Changed?.Invoke();
	}

	private static void Trace(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Cursor {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private async Task<string> Request(string url, bool post)
	{
		if (Interlocked.Exchange(ref _busy, 1) == 1)
		{
			return null;
		}
		try
		{
			string cookie = ((_token == null) ? null : CursorApi.SessionCookie(_token));
			if (cookie == null)
			{
				NeedsRelogin = true;
				return null;
			}
			HttpMethod[] array = ((!post) ? new HttpMethod[1] { HttpMethod.Get } : new HttpMethod[2]
			{
				HttpMethod.Post,
				HttpMethod.Get
			});
			foreach (HttpMethod method in array)
			{
				using HttpRequestMessage req = new HttpRequestMessage(method, url);
				req.Headers.TryAddWithoutValidation("Cookie", cookie);
				req.Headers.TryAddWithoutValidation("Origin", "https://cursor.com");
				req.Headers.TryAddWithoutValidation("Referer", "https://cursor.com/dashboard");
				if (method == HttpMethod.Post)
				{
					req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
				}
				using HttpResponseMessage res = await Http.SendAsync(req);
				string name = ((url == "https://cursor.com/api/dashboard/get-sand-usage-status") ? "sand" : "summary");
				int code = (int)res.StatusCode;
				HttpStatusCode statusCode = res.StatusCode;
				bool flag = ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false);
				if (flag || (code >= 300 && code < 400))
				{
					Trace($"{name}: {method} HTTP {code} → yeniden giriş gerekli");
					NeedsRelogin = true;
					return null;
				}
				if (res.StatusCode == HttpStatusCode.MethodNotAllowed)
				{
					continue;
				}
				string text = ((!res.IsSuccessStatusCode) ? null : (await res.Content.ReadAsStringAsync()));
				string text2 = text;
				Trace($"{name}: {method} HTTP {code}" + ((text2 != null) ? ("; alanlar: " + CursorApi.Shape(text2)) : ""));
				return text2;
			}
			return null;
		}
		catch (Exception ex)
		{
			Trace("istek hatası " + ex.GetType().Name);
			return null;
		}
		finally
		{
			Interlocked.Exchange(ref _busy, 0);
		}
	}
}
