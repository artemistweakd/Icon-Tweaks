using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using IconTweaks.Core;

namespace IconTweaks.Views;

public partial class LockedPage : UserControl, IComponentConnector
{
	private readonly AccountTier _required;

	public LockedPage(string page)
	{
		InitializeComponent();
		_required = Access.ForPage(page);
		AppConfig current = AppConfig.Current;
		bool signedIn = AccountService.SignedIn;
		string text = AccountService.Current?.Name;
		bool flag = _required == AccountTier.Free;
		if (AccountService.InMaintenance)
		{
			Kicker.Text = "MAINTENANCE";
			Title.Text = "Artemis Tweaks is paused";
			Body.Text = ((current.MaintenanceText.Length > 0) ? current.MaintenanceText : "We're working on something. Please check back soon.");
			Perks.ItemsSource = Array.Empty<string>();
			Footnote.Text = "Restore & undo and Settings still work, so you can undo any change.";
			SignInButton.Visibility = (signedIn ? Visibility.Collapsed : Visibility.Visible);
			GetButton.Visibility = Visibility.Collapsed;
			JoinButton.Visibility = ((current.DiscordInviteUrl.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
			RecheckButton.Visibility = ((!signedIn) ? Visibility.Collapsed : Visibility.Visible);
			return;
		}
		if (AccountService.Outdated)
		{
			Kicker.Text = "UPDATE NEEDED";
			Title.Text = "Please update Artemis Tweaks";
			Body.Text = $"This is version {AppVersion.Current}. You need {current.MinVersion} or newer to keep using it. Updating takes a few seconds and keeps your tweaks and settings.";
			Perks.ItemsSource = Array.Empty<string>();
			Footnote.Text = "Restore & undo and Settings still work, so you can undo any change.";
			SignInButton.Visibility = Visibility.Collapsed;
			GetButton.Content = "Check for the update";
			GetButton.Visibility = Visibility.Visible;
			JoinButton.Visibility = Visibility.Collapsed;
			RecheckButton.Visibility = Visibility.Collapsed;
			return;
		}
		if (AccountService.IsBlocked)
		{
			Kicker.Text = "BLOCKED";
			Title.Text = "This account can't use Artemis Tweaks";
			Body.Text = "The Discord account " + text + " has been blocked by the owner. If you think that's a mistake, ask in our Discord server.";
			Perks.ItemsSource = Array.Empty<string>();
			Footnote.Text = "Restore & undo and Settings still work, so you can undo any change.";
			SignInButton.Visibility = Visibility.Collapsed;
			GetButton.Visibility = Visibility.Collapsed;
			JoinButton.Visibility = Visibility.Collapsed;
			RecheckButton.Visibility = Visibility.Visible;
			return;
		}
		if (flag)
		{
			Kicker.Text = "FREE WITH OUR DISCORD";
			Title.Text = (signedIn ? "Get the Free role to continue" : "Sign in to use Artemis Tweaks");
			Body.Text = (signedIn ? ("You're signed in as " + text + ", but that account doesn't have the Free role in our Discord server yet. Join the server and get the role, then check again.") : "Artemis Tweaks is free for members of our Discord server. Join the server, get the Free role, then sign in with Discord so Artemis Tweaks can check it.");
			Perks.ItemsSource = Access.FreeFeatures;
			Footnote.Text = "Restore & undo and Settings always work, even without signing in, so you can undo any change.";
		}
		else if (Access.IsStaffPage(page))
		{
			bool flag2 = _required == AccountTier.Developer;
			Kicker.Text = ((page == "Owner") ? "OWNER ONLY" : (flag2 ? "DEVELOPERS ONLY" : "TESTERS ONLY"));
			Title.Text = ((page == "Owner") ? "Owner panel" : ((page == "Launch") ? "Launch updates" : "Test features"));
			Body.Text = (flag2 ? "This page is for Artemis Tweaks developers. Sign in with a Discord account that has the Developer role in our server." : "This page is for Artemis Tweaks testers. Sign in with a Discord account that has the Tester or Developer role in our server.");
			Perks.ItemsSource = Array.Empty<string>();
			Footnote.Text = (signedIn ? ("Signed in as " + text + ". Roles are checked again each time Artemis Tweaks starts.") : "");
		}
		else
		{
			string text2 = _required.ToString();
			Kicker.Text = text2.ToUpperInvariant();
			(Title.Text, Body.Text) = Describe(page);
			Perks.ItemsSource = Access.PremiumFeatures.Append("Everything in the free version, too");
			Footnote.Text = (signedIn ? ("Signed in as " + text + ". " + text2 + " comes from your role in our Discord server, so it's checked again each time Artemis Tweaks starts.") : (text2 + " comes from your role in our Discord server. Sign in so Artemis Tweaks can check it."));
		}
		SignInButton.Visibility = (signedIn ? Visibility.Collapsed : Visibility.Visible);
		string text3 = StoreUrl(_required);
		if (_required == AccountTier.Ultimate)
		{
			GetButton.Content = "Get Ultimate";
		}
		GetButton.Visibility = ((text3.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
		bool flag3 = GetButton.Visibility == Visibility.Visible && text3 == current.DiscordInviteUrl;
		JoinButton.Visibility = (((current.DiscordInviteUrl.Length <= 0 || (!flag & signedIn)) | flag3) ? Visibility.Collapsed : Visibility.Visible);
		RecheckButton.Visibility = ((!signedIn) ? Visibility.Collapsed : Visibility.Visible);
	}

	private static string StoreUrl(AccountTier required)
	{
		AppConfig current = AppConfig.Current;
		return required switch
		{
			AccountTier.Premium => current.GetPremiumUrl, 
			AccountTier.Ultimate => (current.GetUltimateUrl.Length > 0) ? current.GetUltimateUrl : current.GetPremiumUrl, 
			_ => "", 
		};
	}

	private static (string Title, string Body) Describe(string page)
	{
		switch (page)
		{
		case "Profiles":
			return (Title: "Game profiles", Body: "One-click setups for Fortnite, VALORANT, Roblox, CS2, Minecraft, League and Rocket League: the Windows tweaks each game benefits from, plus high CPU priority for the game.");
		case "Bios":
			return (Title: "BIOS & power", Body: "CPU idle-state (C-state) control, hidden power-saving switches for USB, drives and Wi-Fi, core parking, a RAM speed (XMP) check and one-click restart into your BIOS.");
		case "Ping":
			return (Title: "Ping reducer", Body: "Network tweaks for lower ping and fewer lag spikes, a live lag test, the closest game servers and what's using your bandwidth.");
		case "Macro":
			return (Title: "Macros", Body: "Drag edit: hold your edit key and the select key is pressed for you. Instant build: press a build key and the piece is placed with one quick click. Timing to the millisecond, and an on/off hotkey for each.");
		case "Debloat":
			return (Title: "Debloat apps", Body: "See every preinstalled Windows app and remove the ones you don't use.");
		case "Services":
		case "Input":
		case "Privacy":
		case "Background":
		case "Controller":
		case "Performance":
		case "System":
		case "Customize":
			return (Title: TweakCatalog.CategoryTitle(page), Body: TweakCatalog.Categories.First((CategoryInfo c) => c.Key == page).Subtitle);
		default:
			return (Title: Access.Adjustable.FirstOrDefault(((string Key, string Title) a) => a.Key == page).Title ?? "Premium", Body: $"This part of Artemis Tweaks is in the {Access.ForPage(page)} version.");
		}
	}

	private async void SignIn_Click(object sender, RoutedEventArgs e)
	{
		await Ui.SignInAsync();
	}

	private void Join_Click(object sender, RoutedEventArgs e)
	{
		Ui.OpenUrl(AppConfig.Current.DiscordInviteUrl);
	}

	private void Get_Click(object sender, RoutedEventArgs e)
	{
		if (AccountService.Outdated)
		{
			_ = Ui.CheckForUpdatesAsync();
			return;
		}
		Ui.OpenUrl(StoreUrl(_required));
	}

	private async void Recheck_Click(object sender, RoutedEventArgs e)
	{
		RecheckButton.IsEnabled = false;
		await AccountService.LoadPublishedAsync();
		string text = await AccountService.RefreshAsync();
		RecheckButton.IsEnabled = true;
		if (text != null)
		{
			Ui.Toast(text);
		}
		else if (!AccountService.IsUnlocked(_required))
		{
			Ui.Toast("Discord says this account doesn't have that role yet. If you just got it, give it a minute and try again.");
		}
	}
}
