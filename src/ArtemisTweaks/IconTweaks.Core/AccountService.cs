using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace IconTweaks.Core;

public static class AccountService
{
	private static AccountTier _real = ((!Config.DiscordReady) ? AccountTier.Premium : AccountStore.Default.EffectiveTierOffline(DateTime.UtcNow));

	public static AppConfig Config => AppConfig.Current;

	public static Account? Current => AccountStore.Default.Current;

	public static bool SignedIn => (object)Current != null;

	private static AccountTier SignedOutTier
	{
		get
		{
			if (!Config.DiscordReady)
			{
				return AccountTier.Premium;
			}
			return AccountTier.Guest;
		}
	}

	internal static AccountTier? DebugTier { get; set; }

	public static AccountTier RealTier => DebugTier ?? Bonus.Apply(_real, Current?.Id, Config, DateTime.Now);

	/// <summary>The plan from the Discord role alone, before gifts and events.</summary>
	public static AccountTier RoleTier => _real;

	/// <summary>The owner has asked for a newer version than this one.</summary>
	public static bool Outdated
	{
		get
		{
			AppVersion oldest = AppVersion.Parse(Config.MinVersion);
			return (object)oldest != null && oldest.IsNewerThan(AppVersion.Current) && RealTier != AccountTier.Owner;
		}
	}

	/// <summary>The owner has turned this tweak off for everyone. Developers can still try it.</summary>
	public static bool IsOff(Tweak tweak)
	{
		return Config.TweaksOff.Contains(tweak.Id) && !RealTier.AtLeast(AccountTier.Developer);
	}

	public static AccountTier Tier => Features.Effective(RealTier, SettingsStore.Default.Current.Dev.PreviewTier);

	public static bool GetsTestBuilds => IsUnlocked(Feature.TestFeatures);

	public static bool InMaintenance
	{
		get
		{
			if (Config.Maintenance)
			{
				return RealTier != AccountTier.Owner;
			}
			return false;
		}
	}

	public static bool IsBlocked
	{
		get
		{
			Account current = Current;
			if ((object)current != null && RealTier != AccountTier.Owner)
			{
				return Config.BlockedIds.Contains(current.Id);
			}
			return false;
		}
	}

	public static string BuiltInRepo => AppConfig.BuiltIn.UpdateRepo;

	public static event Action? Changed;

	public static bool IsUnlocked(Feature f)
	{
		return IsUnlocked(Features.Required(f));
	}

	public static bool IsUnlocked(AccountTier required)
	{
		return (required.AtLeast(AccountTier.Tester) ? RealTier : Tier).AtLeast(required);
	}

	public static bool CanOpen(string page)
	{
		if (Access.AlwaysOpen(page))
		{
			return true;
		}
		if (InMaintenance || Outdated)
		{
			return false;
		}
		return (Access.IsStaffPage(page) ? RealTier : Tier).AtLeast(Access.ForPage(page));
	}

	public static bool CanUse(Tweak tweak)
	{
		if (tweak.DevPreview)
		{
			return IsUnlocked(AccountTier.Developer);
		}
		if (InMaintenance || Outdated || IsOff(tweak))
		{
			return false;
		}
		return Tier.AtLeast(RequiredTier(tweak));
	}

	public static AccountTier RequiredTier(Tweak tweak)
	{
		if (tweak.DevPreview)
		{
			return AccountTier.Developer;
		}
		if (Config.TweakTiers.TryGetValue(tweak.Id, out var chosen))
		{
			return chosen;
		}
		AccountTier accountTier = Access.ForCategory(tweak.Category);
		AccountTier? minTier = tweak.MinTier;
		if (minTier.HasValue)
		{
			AccountTier valueOrDefault = minTier.GetValueOrDefault();
			if (valueOrDefault.Rank() > accountTier.Rank())
			{
				accountTier = valueOrDefault;
			}
		}
		return accountTier;
	}

	public static async Task SignInAsync(Action<string> openBrowser, CancellationToken ct = default(CancellationToken))
	{
		var (discordUser, accountTier, token) = await DiscordAuth.SignInAsync(Config, openBrowser, ct);
		AccountStore.Default.Save(new Account(discordUser.Id, discordUser.Name, discordUser.AvatarUrl, accountTier, DateTime.UtcNow), token);
		_real = accountTier;
		Changed?.Invoke();
	}

	public static async Task LoadPublishedAsync()
	{
		RemoteConfig remoteConfig = await RemoteConfigStore.Default.LoadAsync(BuiltInRepo);
		if (remoteConfig != null)
		{
			AppConfig.Use(remoteConfig);
			Changed?.Invoke();
		}
	}

	public static async Task<string?> RefreshAsync()
	{
		AccountStore store = AccountStore.Default;
		Account acc = store.Current;
		if ((object)acc != null)
		{
			string token = store.Token;
			if (token != null)
			{
				try
				{
					var (discordUser, accountTier) = await DiscordAuth.FetchAsync(Config, token);
					store.Save(new Account(discordUser.Id, discordUser.Name, discordUser.AvatarUrl, accountTier, DateTime.UtcNow), token);
					_real = accountTier;
					return null;
				}
				catch (UnauthorizedAccessException ex)
				{
					store.SignOut();
					_real = SignedOutTier;
					return ex.Message;
				}
				catch (Exception ex2) when (((ex2 is HttpRequestException || ex2 is TaskCanceledException) ? 1 : 0) != 0)
				{
					_real = store.EffectiveTierOffline(DateTime.UtcNow);
					return _real.AtLeast(acc.Tier) ? null : "Couldn't reach Discord to confirm your account, so Premium is paused until you're back online.";
				}
				finally
				{
					Changed?.Invoke();
				}
			}
		}
		return null;
	}

	public static void SignOut()
	{
		AccountStore.Default.SignOut();
		_real = SignedOutTier;
		Changed?.Invoke();
	}

	public static void RaiseChanged()
	{
		Changed?.Invoke();
	}
}
