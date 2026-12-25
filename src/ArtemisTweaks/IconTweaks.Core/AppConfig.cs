using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace IconTweaks.Core;

public sealed record AppConfig
{
	public string DiscordClientId { get; init; } = "";

	public string DiscordGuildId { get; init; } = "";

	public List<string> FreeRoleIds { get; init; } = new List<string>();

	public List<string> PremiumRoleIds { get; init; } = new List<string>();

	public List<string> TesterRoleIds { get; init; } = new List<string>();

	public List<string> DeveloperRoleIds { get; init; } = new List<string>();

	public List<string> UltimateRoleIds { get; init; } = new List<string>();

	public List<string> OwnerRoleIds { get; init; } = new List<string>();

	public List<string> OwnerIds { get; init; } = new List<string>();

	public List<string> BlockedIds { get; init; } = new List<string>();

	public Dictionary<string, AccountTier> PageTiers { get; init; } = new Dictionary<string, AccountTier>();

	public bool Maintenance { get; init; }

	public string MaintenanceText { get; init; } = "";

	public string Announcement { get; init; } = "";

	public Dictionary<string, AccountTier> TweakTiers { get; init; } = new Dictionary<string, AccountTier>();

	public HashSet<string> TweaksOff { get; init; } = new HashSet<string>();

	public List<RemoteGift> Gifts { get; init; } = new List<RemoteGift>();

	public string EventName { get; init; } = "";

	public AccountTier? EventTier { get; init; }

	public string EventFrom { get; init; } = "";

	public string EventUntil { get; init; } = "";

	public string AnnouncementTitle { get; init; } = "";

	public string AnnouncementButton { get; init; } = "";

	public string AnnouncementUrl { get; init; } = "";

	public string AnnouncementUntil { get; init; } = "";

	public string AnnouncementFor { get; init; } = "";

	public string MinVersion { get; init; } = "";

	public string Layout { get; init; } = "";

	public bool NoIntro { get; init; }

	public bool HideAssistant { get; init; }

	public string GetUltimateUrl { get; init; } = "";

	public int DiscordRedirectPort { get; init; } = 53134;

	public string GetPremiumUrl { get; init; } = "";

	public string DiscordInviteUrl { get; init; } = "";

	public string UpdateRepo { get; init; } = "";

	public string AiBaseUrl { get; init; } = "https://api.groq.com/openai/v1/chat/completions";

	public string AiModel { get; init; } = "openai/gpt-oss-20b";

	public string AiReasoningFormat { get; init; } = "hidden";

	public string AiReasoningEffort { get; init; } = "low";

	public string AiProxyUrl { get; init; } = "";

	public string AiProxyToken { get; init; } = "";

	public bool DiscordReady
	{
		get
		{
			if (DiscordClientId.Length > 0)
			{
				return DiscordGuildId.Length > 0;
			}
			return false;
		}
	}

	public bool UpdatesReady => Publisher.IsValidRepo(UpdateRepo);

	public string RedirectUri => $"http://localhost:{DiscordRedirectPort}/callback";

	public static AppConfig BuiltIn { get; } = Load();

	public static AppConfig Current { get; private set; } = RemoteConfigStore.Default.Cached()?.ApplyTo(BuiltIn) ?? BuiltIn;

	public static void Use(RemoteConfig? published)
	{
		Current = published?.ApplyTo(BuiltIn) ?? BuiltIn;
	}

	private static AppConfig Load()
	{
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "icontweaks.config.json");
			if (File.Exists(path))
			{
				return Parse(File.ReadAllText(path));
			}
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("IconTweaks.config.json");
			if (stream == null)
			{
				return new AppConfig();
			}
			using StreamReader streamReader = new StreamReader(stream);
			return Parse(streamReader.ReadToEnd());
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return new AppConfig();
		}
	}

	public static AppConfig Parse(string json)
	{
		return JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
		{
			ReadCommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true
		}) ?? new AppConfig();
	}
}
