using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IconTweaks.Core;

/// <summary>Extra access from the owner panel: gifts to one account, and events that unlock a plan for everyone for a few days.</summary>
public static class Bonus
{
	public static IReadOnlyList<AccountTier> Choices { get; } = new AccountTier[2]
	{
		AccountTier.Premium,
		AccountTier.Ultimate
	};

	public static bool IsDay(string text)
	{
		return Day(text).HasValue;
	}

	public static DateTime? Day(string? text)
	{
		return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day) ? day : null;
	}

	public static string Text(DateTime day)
	{
		return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	/// <summary>True until the end of that day. No date means it never ends.</summary>
	public static bool StillOn(string until, DateTime today)
	{
		return until.Length == 0 || (Day(until) is DateTime last && today.Date <= last);
	}

	public static bool EventOn(AppConfig c, DateTime today)
	{
		return c.EventTier.HasValue && Day(c.EventFrom) is DateTime first && Day(c.EventUntil) is DateTime last && today.Date >= first && today.Date <= last;
	}

	/// <summary>The plan an account really gets: its Discord role, or a gift or event if that's higher.</summary>
	public static AccountTier Apply(AccountTier fromRole, string? userId, AppConfig c, DateTime today)
	{
		if (userId == null || c.BlockedIds.Contains(userId))
		{
			return fromRole;
		}
		AccountTier best = fromRole;
		foreach (RemoteGift gift in c.Gifts.Where((RemoteGift g) => g.Id == userId && StillOn(g.Until, today)))
		{
			best = Higher(best, gift.Tier);
		}
		// Events are for people in the server with at least the Free plan.
		if (EventOn(c, today) && fromRole.AtLeast(AccountTier.Free))
		{
			best = Higher(best, c.EventTier.Value.ToString());
		}
		return best;
	}

	private static AccountTier Higher(AccountTier now, string tier)
	{
		return (Enum.TryParse<AccountTier>(tier, out var result) && Choices.Contains(result) && result.Rank() > now.Rank()) ? result : now;
	}
}
