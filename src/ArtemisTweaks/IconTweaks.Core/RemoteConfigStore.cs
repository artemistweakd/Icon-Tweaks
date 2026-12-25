using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IconTweaks.Core;

public sealed class RemoteConfigStore
{
	private static readonly Lazy<RemoteConfigStore> DefaultStore = new Lazy<RemoteConfigStore>(() => new RemoteConfigStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IconTweaks", "artemis-config.json")));

	private readonly string _cache;

	private readonly HttpClient _http;

	private readonly string _api;

	public static RemoteConfigStore Default => DefaultStore.Value;

	public RemoteConfig? Latest { get; private set; }

	public RemoteConfigStore(string cache, HttpMessageHandler? handler = null, string api = "https://api.github.com")
	{
		_cache = cache;
		_api = api;
		_http = ((handler == null) ? new HttpClient() : new HttpClient(handler));
		_http.Timeout = TimeSpan.FromSeconds(10.0);
		_http.DefaultRequestHeaders.UserAgent.ParseAdd("ArtemisTweaks");
	}

	public RemoteConfig? Cached()
	{
		try
		{
			return Latest = (File.Exists(_cache) ? RemoteConfig.Parse(File.ReadAllText(_cache)) : null);
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
		{
			return null;
		}
	}

	public async Task<RemoteConfig?> LoadAsync(string repo, CancellationToken ct = default(CancellationToken))
	{
		if (!Publisher.IsValidRepo(repo))
		{
			return null;
		}
		try
		{
			string text = await GetAsync(Url(repo), ct);
			bool backup = text == null;
			if (text == null)
			{
				text = await GetAsync("https://raw.githubusercontent.com/" + repo + "/HEAD/artemis-config.json", ct);
			}
			if (text == null)
			{
				return null;
			}
			RemoteConfig remoteConfig = RemoteConfig.Parse(text);
			if (backup && Latest != null && remoteConfig.Version < Latest.Version)
			{
				return Latest;
			}
			Remember(remoteConfig, text);
			return remoteConfig;
		}
		catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
		{
			return null;
		}
	}

	/// <summary>Every time the settings were published, newest first.</summary>
	public async Task<List<(string Sha, DateTime When, string Name)>> HistoryAsync(string repo, CancellationToken ct = default(CancellationToken))
	{
		using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, _api + "/repos/" + repo + "/commits?path=artemis-config.json&per_page=30");
		using HttpResponseMessage resp = await _http.SendAsync(req, ct);
		if (!resp.IsSuccessStatusCode)
		{
			throw new InvalidOperationException((resp.StatusCode == HttpStatusCode.Forbidden) ? "GitHub is limiting how often this PC can ask. Try again in an hour." : $"GitHub said {(int)resp.StatusCode}.");
		}
		using JsonDocument doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
		List<(string, DateTime, string)> list = new List<(string, DateTime, string)>();
		foreach (JsonElement item in doc.RootElement.EnumerateArray())
		{
			JsonElement commit = item.GetProperty("commit");
			list.Add((item.GetProperty("sha").GetString(), commit.GetProperty("committer").GetProperty("date").GetDateTime().ToLocalTime(), (commit.GetProperty("message").GetString() ?? "").Split('\n')[0]));
		}
		return list;
	}

	public async Task<RemoteConfig> AtAsync(string repo, string sha, CancellationToken ct = default(CancellationToken))
	{
		string text = await GetAsync(Url(repo) + "?ref=" + Uri.EscapeDataString(sha), ct) ?? throw new InvalidOperationException("GitHub didn't return that version.");
		return RemoteConfig.Parse(text);
	}

	private async Task<string?> GetAsync(string url, CancellationToken ct)
	{
		using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
		req.Headers.Accept.ParseAdd("application/vnd.github.raw+json");
		req.Headers.CacheControl = new CacheControlHeaderValue
		{
			NoCache = true
		};
		using HttpResponseMessage resp = await _http.SendAsync(req, ct);
		return (!resp.IsSuccessStatusCode) ? null : (await resp.Content.ReadAsStringAsync(ct));
	}

	public async Task<RemoteConfig> PublishAsync(string repo, RemoteConfig config, string token, CancellationToken ct = default(CancellationToken))
	{
		string text = config.Problem();
		if (text != null)
		{
			throw new InvalidOperationException(text);
		}
		if (!Publisher.IsValidRepo(repo))
		{
			throw new InvalidOperationException("No GitHub repository is set in the config.");
		}
		string sha = null;
		using (HttpRequestMessage get = Request(HttpMethod.Get, repo, token))
		{
			using HttpResponseMessage live = await _http.SendAsync(get, ct);
			if (live.StatusCode == HttpStatusCode.Unauthorized)
			{
				throw new InvalidOperationException("GitHub didn't accept the token. Check it hasn't expired.");
			}
			if (live.IsSuccessStatusCode)
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(await live.Content.ReadAsStringAsync(ct));
				sha = jsonDocument.RootElement.GetProperty("sha").GetString();
				int version;
				try
				{
					version = RemoteConfig.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(jsonDocument.RootElement.GetProperty("content").GetString() ?? "")).TrimStart('\ufeff')).Version;
				}
				catch (Exception ex) when (ex is JsonException || ex is FormatException)
				{
					version = config.Version;
				}
				if (version != config.Version)
				{
					throw new InvalidOperationException($"Settings version {version} was published after you opened this page. Click Reload published, then make your changes again.");
				}
			}
			else if (live.StatusCode != HttpStatusCode.NotFound)
			{
				throw new InvalidOperationException(Explain(live.StatusCode, repo));
			}
		}
		RemoteConfig next = config.Clone();
		next.Version++;
		string json = next.ToJson();
		using HttpRequestMessage put = Request(HttpMethod.Put, repo, token);
		string message = $"Artemis settings v{next.Version}";
		string content = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
		put.Content = new StringContent((sha == null) ? JsonSerializer.Serialize(new { message, content }) : JsonSerializer.Serialize(new { message, content, sha }), Encoding.UTF8, "application/json");
		using HttpResponseMessage httpResponseMessage = await _http.SendAsync(put, ct);
		if (!httpResponseMessage.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(Explain(httpResponseMessage.StatusCode, repo));
		}
		Remember(next, json);
		return next;
	}

	private static string Explain(HttpStatusCode code, string repo)
	{
		return code switch
		{
			HttpStatusCode.Unauthorized => "GitHub didn't accept the token. Check it hasn't expired.", 
			HttpStatusCode.Forbidden => "The token can't write to " + repo + ". It needs \"Contents: Read and write\" access to it.", 
			HttpStatusCode.NotFound => "The token can't write to " + repo + ". It needs \"Contents: Read and write\" access to it.", 
			HttpStatusCode.Conflict => "Someone published settings at the same time. Click Reload published and try again.", 
			_ => $"GitHub said {(int)code} ({code}). Nothing was published.", 
		};
	}

	private void Remember(RemoteConfig config, string json)
	{
		Latest = config;
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_cache));
			File.WriteAllText(_cache, json);
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
		{
		}
	}

	private string Url(string repo)
	{
		return _api + "/repos/" + repo + "/contents/artemis-config.json";
	}

	private HttpRequestMessage Request(HttpMethod method, string repo, string token)
	{
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(method, Url(repo));
		httpRequestMessage.Headers.Accept.ParseAdd("application/vnd.github+json");
		httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		httpRequestMessage.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
		return httpRequestMessage;
	}
}
