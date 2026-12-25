using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IconTweaks.Core;

public sealed class RemoteConfig
{
	public const string FileName = "artemis-config.json";

	public static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		WriteIndented = true
	};

	public int Version { get; set; }

	public string ClientId { get; set; } = "";

	public string GuildId { get; set; } = "";

	public RemoteRoles Roles { get; set; } = new RemoteRoles();

	public List<string> Owners { get; set; } = new List<string>();

	public RemotePermissions Permissions { get; set; } = new RemotePermissions();

	public List<string> Blocked { get; set; } = new List<string>();

	public string Announcement { get; set; } = "";

	public bool Maintenance { get; set; }

	public string MaintenanceText { get; set; } = "";

	public string PremiumUrl { get; set; } = "";

	public string UltimateUrl { get; set; } = "";

	public string InviteUrl { get; set; } = "";

	/// <summary>The Discord role that unlocks the separate Zero Delay app, and where its "Get" button goes. Only that app reads these.</summary>
	public string ZeroDelayRole { get; set; } = "";

	public string ZeroDelayUrl { get; set; } = "";

	/// <summary>Names next to blocked IDs, so the owner knows who's who.</summary>
	public Dictionary<string, string> BlockedNames { get; set; } = new Dictionary<string, string>();

	public List<RemoteGift> Gifts { get; set; } = new List<RemoteGift>();

	/// <summary>An event unlocks a plan for everyone in the server between two days.</summary>
	public string EventName { get; set; } = "";

	public string EventTier { get; set; } = "";

	public string EventFrom { get; set; } = "";

	public string EventUntil { get; set; } = "";

	public string AnnouncementTitle { get; set; } = "";

	public string AnnouncementButton { get; set; } = "";

	public string AnnouncementUrl { get; set; } = "";

	public string AnnouncementUntil { get; set; } = "";

	/// <summary>Everyone (empty), Free or Paid.</summary>
	public string AnnouncementFor { get; set; } = "";

	/// <summary>Older versions have to update before they can be used.</summary>
	public string MinVersion { get; set; } = "";

	/// <summary>Always (empty), Once, Advanced or Legacy.</summary>
	public string Layout { get; set; } = "";

	public bool NoIntro { get; set; }

	public bool HideAssistant { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Other { get; set; }

	public static IReadOnlyList<AccountTier> Choices { get; } = new AccountTier[4]
	{
		AccountTier.Free,
		AccountTier.Premium,
		AccountTier.Ultimate,
		AccountTier.Developer
	};

	public static RemoteConfig Parse(string json)
	{
		RemoteConfig? remoteConfig = JsonSerializer.Deserialize<RemoteConfig>(json, Json) ?? throw new JsonException("The published settings are empty.");
		RemoteConfig remoteConfig2 = remoteConfig;
		if (remoteConfig2.ClientId == null)
		{
			string text = (remoteConfig2.ClientId = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.GuildId == null)
		{
			string text = (remoteConfig2.GuildId = "");
		}
		remoteConfig2 = remoteConfig;
		RemoteRoles remoteRoles;
		if (remoteConfig2.Roles == null)
		{
			remoteRoles = (remoteConfig2.Roles = new RemoteRoles());
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Free == null)
		{
			string text = (remoteRoles.Free = "");
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Premium == null)
		{
			string text = (remoteRoles.Premium = "");
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Ultimate == null)
		{
			string text = (remoteRoles.Ultimate = "");
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Tester == null)
		{
			string text = (remoteRoles.Tester = "");
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Developer == null)
		{
			string text = (remoteRoles.Developer = "");
		}
		remoteRoles = remoteConfig.Roles;
		if (remoteRoles.Owner == null)
		{
			string text = (remoteRoles.Owner = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.Owners == null)
		{
			List<string> list = (remoteConfig2.Owners = new List<string>());
		}
		remoteConfig2 = remoteConfig;
		RemotePermissions remotePermissions;
		if (remoteConfig2.Permissions == null)
		{
			remotePermissions = (remoteConfig2.Permissions = new RemotePermissions());
		}
		remotePermissions = remoteConfig.Permissions;
		if (remotePermissions.Pages == null)
		{
			Dictionary<string, string> dictionary = (remotePermissions.Pages = new Dictionary<string, string>());
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.Blocked == null)
		{
			List<string> list = (remoteConfig2.Blocked = new List<string>());
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.Announcement == null)
		{
			string text = (remoteConfig2.Announcement = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.MaintenanceText == null)
		{
			string text = (remoteConfig2.MaintenanceText = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.PremiumUrl == null)
		{
			string text = (remoteConfig2.PremiumUrl = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.UltimateUrl == null)
		{
			string text = (remoteConfig2.UltimateUrl = "");
		}
		remoteConfig2 = remoteConfig;
		if (remoteConfig2.InviteUrl == null)
		{
			string text = (remoteConfig2.InviteUrl = "");
		}
		if (remoteConfig.ZeroDelayRole == null)
		{
			remoteConfig.ZeroDelayRole = "";
		}
		remoteConfig.Permissions.Tweaks ??= new Dictionary<string, string>();
		remoteConfig.Permissions.Off ??= new List<string>();
		remoteConfig.BlockedNames ??= new Dictionary<string, string>();
		remoteConfig.Gifts ??= new List<RemoteGift>();
		remoteConfig.Gifts.RemoveAll((RemoteGift g) => g == null);
		foreach (RemoteGift gift in remoteConfig.Gifts)
		{
			gift.Id ??= "";
			gift.Name ??= "";
			gift.Tier ??= "";
			gift.Until ??= "";
		}
		remoteConfig.EventName ??= "";
		remoteConfig.EventTier ??= "";
		remoteConfig.EventFrom ??= "";
		remoteConfig.EventUntil ??= "";
		remoteConfig.AnnouncementTitle ??= "";
		remoteConfig.AnnouncementButton ??= "";
		remoteConfig.AnnouncementUrl ??= "";
		remoteConfig.AnnouncementUntil ??= "";
		remoteConfig.AnnouncementFor ??= "";
		remoteConfig.MinVersion ??= "";
		remoteConfig.Layout ??= "";
		if (remoteConfig.ZeroDelayUrl == null)
		{
			remoteConfig.ZeroDelayUrl = "";
		}
		return remoteConfig;
	}

	public string ToJson()
	{
		return JsonSerializer.Serialize(this, Json);
	}

	public RemoteConfig Clone()
	{
		return Parse(ToJson());
	}

	public static RemoteConfig From(AppConfig c)
	{
		return new RemoteConfig
		{
			ClientId = c.DiscordClientId,
			GuildId = c.DiscordGuildId,
			Roles = new RemoteRoles
			{
				Free = (c.FreeRoleIds.FirstOrDefault() ?? ""),
				Premium = (c.PremiumRoleIds.FirstOrDefault() ?? ""),
				Ultimate = (c.UltimateRoleIds.FirstOrDefault() ?? ""),
				Tester = (c.TesterRoleIds.FirstOrDefault() ?? ""),
				Developer = (c.DeveloperRoleIds.FirstOrDefault() ?? ""),
				Owner = (c.OwnerRoleIds.FirstOrDefault() ?? "")
			},
			Owners = c.OwnerIds.ToList()
		};
	}

	public AppConfig ApplyTo(AppConfig b)
	{
		if (Problem() != null)
		{
			return b;
		}
		Dictionary<string, AccountTier> dictionary = new Dictionary<string, AccountTier>();
		foreach (KeyValuePair<string, string> page in Permissions.Pages)
		{
			if (Enum.TryParse<AccountTier>(page.Value, out var result) && Choices.Contains(result))
			{
				dictionary[page.Key] = result;
			}
		}
		Dictionary<string, AccountTier> tweaks = new Dictionary<string, AccountTier>();
		foreach (KeyValuePair<string, string> tweak in Permissions.Tweaks)
		{
			if (Enum.TryParse<AccountTier>(tweak.Value, out var result2) && Choices.Contains(result2))
			{
				tweaks[tweak.Key] = result2;
			}
		}
		return b with
		{
			DiscordClientId = ClientId,
			DiscordGuildId = GuildId,
			FreeRoleIds = One(Roles.Free),
			PremiumRoleIds = One(Roles.Premium),
			UltimateRoleIds = One(Roles.Ultimate),
			TesterRoleIds = One(Roles.Tester),
			DeveloperRoleIds = One(Roles.Developer),
			OwnerRoleIds = One(Roles.Owner),
			OwnerIds = Owners.ToList(),
			BlockedIds = Blocked.ToList(),
			PageTiers = dictionary,
			TweakTiers = tweaks,
			TweaksOff = Permissions.Off.ToHashSet(),
			Gifts = Gifts.ToList(),
			EventName = EventName,
			EventTier = ((Enum.TryParse<AccountTier>(EventTier, out var eventTier) && Bonus.Choices.Contains(eventTier)) ? eventTier : null),
			EventFrom = EventFrom,
			EventUntil = EventUntil,
			AnnouncementTitle = AnnouncementTitle,
			AnnouncementButton = AnnouncementButton,
			AnnouncementUrl = AnnouncementUrl,
			AnnouncementUntil = AnnouncementUntil,
			AnnouncementFor = AnnouncementFor,
			MinVersion = MinVersion,
			Layout = Layout,
			NoIntro = NoIntro,
			HideAssistant = HideAssistant,
			Maintenance = Maintenance,
			MaintenanceText = MaintenanceText,
			Announcement = Announcement,
			GetPremiumUrl = ((PremiumUrl.Length > 0) ? PremiumUrl : b.GetPremiumUrl),
			GetUltimateUrl = ((UltimateUrl.Length > 0) ? UltimateUrl : b.GetUltimateUrl),
			DiscordInviteUrl = ((InviteUrl.Length > 0) ? InviteUrl : b.DiscordInviteUrl)
		};
		static List<string> One(string id)
		{
			if (id.Length <= 0)
			{
				return new List<string>();
			}
			return new List<string> { id };
		}
	}

	public string? Problem()
	{
		if (!Id(ClientId))
		{
			return "The client ID should be 15 to 21 digits.";
		}
		if (!Id(GuildId))
		{
			return "The server ID should be 15 to 21 digits.";
		}
		string[] array = new string[6] { Roles.Free, Roles.Premium, Roles.Ultimate, Roles.Tester, Roles.Developer, Roles.Owner }.Where((string r) => r.Length > 0).ToArray();
		if (!array.All(Id))
		{
			return "Role IDs are 15 to 21 digits. Leave one empty to turn that role off.";
		}
		if (array.Distinct().Count() != array.Length)
		{
			return "Two roles have the same ID. Each role needs its own.";
		}
		if (ZeroDelayRole.Length > 0 && !Id(ZeroDelayRole))
		{
			return "The Zero Delay role ID should be 15 to 21 digits.";
		}
		if (Roles.Owner.Length == 0 || Owners.Count == 0)
		{
			return "Keep an Owner role ID and at least one owner, or nobody could open this panel.";
		}
		if (!Owners.All(Id))
		{
			return "Owner IDs are Discord user IDs, 15 to 21 digits.";
		}
		if (!Blocked.All(Id))
		{
			return "Blocked accounts are Discord user IDs, 15 to 21 digits.";
		}
		if (Gifts.Any((RemoteGift g) => !Id(g.Id) || !Bonus.Choices.Any((AccountTier t) => t.ToString() == g.Tier) || (g.Until.Length > 0 && !Bonus.IsDay(g.Until))))
		{
			return "Each gift needs a Discord user ID, Premium or Ultimate, and a date like 2027-01-31 (or no date).";
		}
		if (EventTier.Length > 0 && (!Bonus.Choices.Any((AccountTier t) => t.ToString() == EventTier) || !Bonus.IsDay(EventFrom) || !Bonus.IsDay(EventUntil) || Bonus.Day(EventFrom) > Bonus.Day(EventUntil)))
		{
			return "The event needs a first and a last day, like 2027-01-31, with the last one on or after the first.";
		}
		if (AnnouncementUntil.Length > 0 && !Bonus.IsDay(AnnouncementUntil))
		{
			return "Write the announcement's last day like 2027-01-31, or leave it empty.";
		}
		if (AnnouncementUrl.Length > 0 != AnnouncementButton.Length > 0)
		{
			return "An announcement button needs both a name and a link.";
		}
		if (MinVersion.Length > 0 && AppVersion.Parse(MinVersion) == null)
		{
			return "Write the oldest allowed version like 2.3.1, or leave it empty.";
		}
		if (Announcement.Length > 500 || MaintenanceText.Length > 500)
		{
			return "Keep messages under 500 characters.";
		}
		string[] array2 = new string[5] { PremiumUrl, UltimateUrl, InviteUrl, ZeroDelayUrl, AnnouncementUrl };
		foreach (string text in array2)
		{
			if (text.Length > 0 && (!Uri.TryCreate(text, UriKind.Absolute, out Uri result) || !(result.Scheme == Uri.UriSchemeHttps) || text.Contains('"')))
			{
				return "Links must be full https:// addresses.";
			}
		}
		return null;
		static bool Id(string s)
		{
			if (s.Length >= 15 && s.Length <= 21)
			{
				return s.All(char.IsAsciiDigit);
			}
			return false;
		}
	}
}
