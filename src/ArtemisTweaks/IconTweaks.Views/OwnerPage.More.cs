using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using IconTweaks.Core;
using Microsoft.Win32;

namespace IconTweaks.Views;

/// <summary>The rest of the owner panel: tweaks, gifts, events, app options, Discord posts, stats and history.</summary>
public sealed partial class OwnerPage
{
	private const int MostRows = 40;

	private string _tweakSearch = "";

	private string _tweakFilter = "All";

	private DiscordPost _post = new DiscordPost("", "", "", "", "", PingEveryone: false);

	// ---------- small building blocks

	private static StackPanel Stack(params UIElement[] children)
	{
		StackPanel panel = new StackPanel();
		foreach (UIElement child in children)
		{
			panel.Children.Add(child);
		}
		return panel;
	}

	private static Button Small(string text, Action click, string style = "SecondaryButton", string name = null)
	{
		Button button = new Button
		{
			Style = Res<Style>(style),
			Content = text,
			Margin = new Thickness(0.0, 0.0, 8.0, 8.0)
		};
		AutomationProperties.SetName(button, name ?? text);
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	private static WrapPanel Chips(string group, string selected, IEnumerable<(string Key, string Text)> choices, Action<string> changed, string name = "")
	{
		WrapPanel panel = new WrapPanel();
		foreach (var (key, text) in choices)
		{
			RadioButton chip = new RadioButton
			{
				Content = text,
				Style = Res<Style>("FilterChip"),
				GroupName = group,
				IsChecked = (key == selected),
				Margin = new Thickness(0.0, 0.0, 6.0, 6.0)
			};
			AutomationProperties.SetName(chip, (name.Length > 0) ? (name + ": " + text) : text);
			chip.Checked += delegate
			{
				changed(key);
			};
			panel.Children.Add(chip);
		}
		return panel;
	}

	private static Border Line()
	{
		Border line = new Border
		{
			Height = 1.0
		};
		line.SetResourceReference(Border.BackgroundProperty, "LineBrush");
		return line;
	}

	private UIElement Toggle(string title, string note, bool on, Action<bool> changed)
	{
		CheckBox toggle = new CheckBox
		{
			Style = Res<Style>("ToggleSwitch"),
			IsChecked = on,
			VerticalAlignment = VerticalAlignment.Center
		};
		AutomationProperties.SetName(toggle, title);
		toggle.Click += delegate
		{
			changed(toggle.IsChecked == true);
			Refresh();
		};
		DockPanel row = new DockPanel();
		DockPanel.SetDock(toggle, Dock.Right);
		row.Children.Add(toggle);
		StackPanel text = Stack(Txt(title, "H2"), Note(note));
		text.Margin = new Thickness(0.0, 0.0, 20.0, 0.0);
		row.Children.Add(text);
		return row;
	}

	/// <summary>A row with a title, a smaller line under it, and buttons on the right.</summary>
	private static DockPanel Item(string title, string note, params UIElement[] right)
	{
		DockPanel row = new DockPanel
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 10.0)
		};
		StackPanel buttons = Row();
		buttons.VerticalAlignment = VerticalAlignment.Center;
		foreach (UIElement item in right)
		{
			((FrameworkElement)item).Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
			buttons.Children.Add(item);
		}
		DockPanel.SetDock(buttons, Dock.Right);
		row.Children.Add(buttons);
		TextBlock head = Txt(title, "H2", 14.0);
		head.TextWrapping = TextWrapping.Wrap;
		StackPanel text = Stack(head, Txt(note, "Body", 12.0));
		text.VerticalAlignment = VerticalAlignment.Center;
		row.Children.Add(text);
		return row;
	}

	private static string Nice(string day)
	{
		return (Bonus.Day(day) is DateTime d) ? d.ToString("d MMM yyyy") : "no end date";
	}

	private static bool IsId(string id)
	{
		return id.Length >= 15 && id.Length <= 21 && id.All(char.IsAsciiDigit);
	}

	// ---------- Tweaks: move any tweak to another plan, or pause it

	private UIElement TweaksTab()
	{
		StackPanel list = new StackPanel();
		TextBlock count = Txt("", "Body", 12.0);
		count.Margin = new Thickness(0.0, 10.0, 0.0, 4.0);
		DateTime typed = DateTime.MinValue;
		StackPanel top = Stack(Txt("Every tweak", "H2"),
			Note("Move a tweak to another plan, or pause it if it causes trouble. A paused tweak can't be turned on, but anyone who already has it on can still turn it off. People also need a plan that opens the page it's on."),
			Label("FIND A TWEAK", 14.0),
			WithHint(Input(_tweakSearch, "Find a tweak"), "Name or keyword", (string v) =>
			{
				_tweakSearch = v;
				Show();
			}));
		WrapPanel filters = Chips("TweakFilter", _tweakFilter, new (string, string)[4] { ("All", "All"), ("Changed", "Changed by you"), ("Ultimate", "Ultimate"), ("Off", "Paused") }, (string v) =>
		{
			_tweakFilter = v;
			Show();
		});
		filters.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		top.Children.Add(filters);
		top.Children.Add(count);
		top.Children.Add(list);
		top.Children.Add(Small("Put every tweak back to normal", async () =>
		{
			if (await Ui.ConfirmAsync("Put every tweak back to normal?", "This clears every plan change and pause on this tab. Nothing goes live until you publish.", "Reset", "Cancel", danger: true))
			{
				_draft.Permissions.Tweaks.Clear();
				_draft.Permissions.Off.Clear();
				Show();
				Refresh();
			}
		}));
		Show();
		return Card(top);

		void Show()
		{
			list.Children.Clear();
			string[] words = _tweakSearch.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			List<Tweak> found = TweakCatalog.All.Where((Tweak t) => !t.DevPreview && words.All((string w) => (t.Title + " " + t.Keywords + " " + t.Id).Contains(w, StringComparison.OrdinalIgnoreCase)) && _tweakFilter switch
			{
				"Changed" => _draft.Permissions.Tweaks.ContainsKey(t.Id) || _draft.Permissions.Off.Contains(t.Id),
				"Ultimate" => Plan(t) == AccountTier.Ultimate,
				"Off" => _draft.Permissions.Off.Contains(t.Id),
				_ => true
			}).ToList();
			count.Text = (found.Count > MostRows) ? $"Showing {MostRows} of {found.Count}. Type a name to narrow it down." : ((found.Count == 0) ? "Nothing here." : $"{found.Count} tweak{((found.Count == 1) ? "" : "s")}");
			foreach (Tweak t in found.Take(MostRows))
			{
				list.Children.Add(Line());
				list.Children.Add(TweakRow(t));
			}
		}
	}

	private AccountTier Usual(Tweak t)
	{
		AccountTier page = (_draft.Permissions.Pages.TryGetValue((t.Category == "Network") ? "Ping" : t.Category, out var value) && Enum.TryParse<AccountTier>(value, out var result)) ? result : ((t.Category == "Gaming") ? AccountTier.Free : AccountTier.Premium);
		return (t.MinTier.HasValue && t.MinTier.Value.Rank() > page.Rank()) ? t.MinTier.Value : page;
	}

	private AccountTier Plan(Tweak t)
	{
		return (_draft.Permissions.Tweaks.TryGetValue(t.Id, out var value) && Enum.TryParse<AccountTier>(value, out var result)) ? result : Usual(t);
	}

	private UIElement TweakRow(Tweak t)
	{
		AccountTier usual = Usual(t);
		string now = _draft.Permissions.Off.Contains(t.Id) ? "Off" : (_draft.Permissions.Tweaks.TryGetValue(t.Id, out var chosen) ? chosen : "");
		WrapPanel chips = Chips("Tweak" + t.Id, now, new (string, string)[6] { ("", "Normal"), ("Free", "Free"), ("Premium", "Premium"), ("Ultimate", "Ultimate"), ("Developer", "Dev"), ("Off", "Paused") }, (string v) =>
		{
			_draft.Permissions.Off.Remove(t.Id);
			_draft.Permissions.Tweaks.Remove(t.Id);
			if (v == "Off")
			{
				_draft.Permissions.Off.Add(t.Id);
			}
			else if (v.Length > 0)
			{
				_draft.Permissions.Tweaks[t.Id] = v;
			}
			Refresh();
		}, t.Title);
		chips.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		DockPanel title = Item(t.Title, TweakCatalog.CategoryTitle(t.Category) + ", normally " + usual);
		title.Margin = new Thickness(0.0, 12.0, 0.0, 8.0);
		return Stack(title, chips);
	}

	// ---------- Gifts: give one account Premium or Ultimate

	private UIElement GiftsTab()
	{
		StackPanel list = new StackPanel
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		string id = "";
		string name = "";
		string tier = "Premium";
		string days = "30";
		StackPanel form = new StackPanel();
		Build();
		StackPanel saved = Stack(Txt("People with a gift", "H2"), list);
		Show();
		StackPanel page = Stack(Card(form), Below(Card(saved)));
		return page;

		void Build()
		{
			form.Children.Clear();
			form.Children.Add(Txt("Give someone access", "H2"));
			form.Children.Add(Note("Unlocks Premium or Ultimate for one Discord account without a role: giveaways, trials, helpers and creators. It ends by itself. They still have to sign in with Discord."));
			form.Children.Add(Field("DISCORD USER ID", id, "Right-click them in Discord > Copy User ID", (string v) =>
			{
				id = v;
			}));
			form.Children.Add(Field("NAME (so you know who it is)", name, "Optional", (string v) =>
			{
				name = v;
			}));
			form.Children.Add(Note("Your settings file is public on GitHub, so use a nickname, not a real name."));
			form.Children.Add(Label("WHAT THEY GET", 14.0));
			form.Children.Add(Chips("GiftTier", tier, new (string, string)[2] { ("Premium", "Premium"), ("Ultimate", "Ultimate") }, (string v) =>
			{
				tier = v;
			}));
			form.Children.Add(Label("FOR HOW LONG", 8.0));
			form.Children.Add(Chips("GiftDays", days, new (string, string)[6] { ("1", "1 day"), ("3", "3 days"), ("7", "7 days"), ("30", "30 days"), ("365", "1 year"), ("", "Forever") }, (string v) =>
			{
				days = v;
			}));
			Button give = Small("Give access", Give, "PrimaryButton");
			give.HorizontalAlignment = HorizontalAlignment.Left;
			give.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
			form.Children.Add(give);
		}

		void Give()
		{
			if (!IsId(id))
			{
				Ui.Toast("Enter a Discord user ID, 15 to 21 digits.");
				return;
			}
			_draft.Gifts.RemoveAll((RemoteGift g) => g.Id == id);
			_draft.Gifts.Add(new RemoteGift
			{
				Id = id,
				Name = name,
				Tier = tier,
				Until = ((days.Length == 0) ? "" : Bonus.Text(DateTime.Now.AddDays(int.Parse(days))))
			});
			id = (name = "");
			Build();
			Show();
			Ui.Toast("Added. Publish to make it live.");
		}

		void Show()
		{
			list.Children.Clear();
			if (_draft.Gifts.Count == 0)
			{
				list.Children.Add(Txt("Nobody yet.", "Body"));
			}
			foreach (RemoteGift g in _draft.Gifts.ToList())
			{
				bool on = Bonus.StillOn(g.Until, DateTime.Now);
				list.Children.Add(Item((g.Name.Length > 0) ? g.Name : g.Id, $"{g.Tier}, {(on ? ((g.Until.Length > 0) ? ("until " + Nice(g.Until)) : "forever") : ("ended " + Nice(g.Until)))}{((g.Name.Length > 0) ? ("  (" + g.Id + ")") : "")}",
					Small("+30 days", () =>
					{
						DateTime from = (Bonus.Day(g.Until) is DateTime d && d > DateTime.Now) ? d : DateTime.Now;
						g.Until = Bonus.Text(from.AddDays(30.0));
						Show();
					}, "SecondaryButton", "Add 30 days for " + g.Id),
					Small("Remove", () =>
					{
						_draft.Gifts.Remove(g);
						Show();
					}, "SecondaryButton", "Remove " + g.Id)));
			}
			if (_draft.Gifts.Any((RemoteGift g) => !Bonus.StillOn(g.Until, DateTime.Now)))
			{
				list.Children.Add(Small("Clear the ones that ended", () =>
				{
					_draft.Gifts.RemoveAll((RemoteGift g) => !Bonus.StillOn(g.Until, DateTime.Now));
					Show();
				}));
			}
			Refresh();
		}
	}

	// ---------- Events: unlock a plan for everyone for a few days

	private UIElement EventsTab()
	{
		StackPanel body = new StackPanel();
		Build();
		return Card(body);

		void Build()
		{
			body.Children.Clear();
			body.Children.Add(Txt("Free Premium or Ultimate event", "H2"));
			body.Children.Add(Note("Unlocks a plan for everyone in your server for a few days, like a free weekend. It starts and stops by itself, people see a message when they open the app, and paid roles aren't affected."));
			body.Children.Add(Label("WHAT EVERYONE GETS", 16.0));
			body.Children.Add(Chips("EventTier", _draft.EventTier, new (string, string)[3] { ("", "No event"), ("Premium", "Premium"), ("Ultimate", "Ultimate") }, (string v) =>
			{
				_draft.EventTier = v;
				if (v.Length > 0 && _draft.EventFrom.Length == 0)
				{
					Days(DateTime.Now, 2);
				}
				Build();
				Refresh();
			}));
			if (_draft.EventTier.Length == 0)
			{
				return;
			}
			body.Children.Add(Field("NAME", _draft.EventName, "Like Free Ultimate weekend", (string v) =>
			{
				_draft.EventName = v;
			}));
			Grid dates = new Grid
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(),
					new ColumnDefinition
					{
						Width = new GridLength(20.0)
					},
					new ColumnDefinition()
				}
			};
			dates.Children.Add(Field("FIRST DAY", _draft.EventFrom, "2027-01-31", (string v) =>
			{
				_draft.EventFrom = v;
			}));
			FrameworkElement last = Field("LAST DAY", _draft.EventUntil, "2027-02-01", (string v) =>
			{
				_draft.EventUntil = v;
			});
			Grid.SetColumn(last, 2);
			dates.Children.Add(last);
			body.Children.Add(dates);
			body.Children.Add(Label("OR PICK", 14.0));
			WrapPanel quick = new WrapPanel();
			DateTime today = DateTime.Now.Date;
			DateTime saturday = today.AddDays(((int)DayOfWeek.Saturday - (int)today.DayOfWeek + 7) % 7);
			quick.Children.Add(Small("Today only", () => Pick(today, 1)));
			quick.Children.Add(Small("This weekend", () => Pick(saturday, 2)));
			quick.Children.Add(Small("Next 3 days", () => Pick(today, 3)));
			quick.Children.Add(Small("Next 7 days", () => Pick(today, 7)));
			body.Children.Add(quick);
			body.Children.Add(Note("It follows the date on each person's PC, so it starts at midnight where they live."));
		}

		void Pick(DateTime from, int days)
		{
			Days(from, days);
			Build();
			Refresh();
		}

		void Days(DateTime from, int days)
		{
			_draft.EventFrom = Bonus.Text(from);
			_draft.EventUntil = Bonus.Text(from.AddDays(days - 1));
		}
	}

	// ---------- App: how the app behaves for everyone

	private UIElement AppTab()
	{
		AppVersion mine = AppVersion.Current;
		StackPanel update = Stack(Txt("Oldest version allowed", "H2"),
			Note("People on an older version have to update before they can use the app again. Use it after fixing something serious. Restore & undo keeps working for them. You can't set it higher than the version you're running."),
			Field("OLDEST VERSION", _draft.MinVersion, "Empty lets everyone keep their version", (string v) =>
			{
				_draft.MinVersion = v;
			}));
		Button use = Small($"Require {mine} (this version)", () =>
		{
			_draft.MinVersion = mine.ToString();
			ShowTab();
		});
		use.HorizontalAlignment = HorizontalAlignment.Left;
		use.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
		update.Children.Add(use);
		StackPanel layout = Stack(Txt("Choose your layout", "H2"), Note("The question people get when the app opens."));
		WrapPanel picks = Chips("LayoutMode", _draft.Layout, new (string, string)[4] { ("", "Ask every time"), ("Once", "Ask once"), ("Advanced", "Always Advanced"), ("Legacy", "Always Legacy") }, (string v) =>
		{
			_draft.Layout = v;
			Refresh();
		});
		picks.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		layout.Children.Add(picks);
		string view = SettingsStore.Default.Current.Dev.PreviewTier?.ToString() ?? "";
		StackPanel look = Stack(Txt("See the app as someone else", "H2"), Note("Only changes what you see on this PC. Your owner tools stay."));
		WrapPanel looks = Chips("OwnerView", view, new (string, string)[5] { ("", "Me"), ("Guest", "No role"), ("Free", "Free"), ("Premium", "Premium"), ("Ultimate", "Ultimate") }, (string v) =>
		{
			SettingsStore.Default.Update((AppSettings c) =>
			{
				c.Dev.PreviewTier = ((v.Length == 0) ? null : Enum.Parse<AccountTier>(v));
			});
			AccountService.RaiseChanged();
		});
		looks.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		look.Children.Add(looks);
		return Stack(Card(update), Below(Card(layout)),
			Below(Card(Toggle("Start-up animation", "The spinning logo when the app opens.", !_draft.NoIntro, (bool on) =>
			{
				_draft.NoIntro = !on;
			}))),
			Below(Card(Toggle("Floating AI assistant button", "The round logo button in the bottom right corner.", !_draft.HideAssistant, (bool on) =>
			{
				_draft.HideAssistant = !on;
			}))),
			Below(Card(look)));
	}

	// ---------- Discord: post to a channel through its webhook

	private UIElement DiscordTab()
	{
		StackPanel form = new StackPanel();
		PasswordBox hook = new PasswordBox
		{
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			VerticalContentAlignment = VerticalAlignment.Center,
			Password = (Dpapi.Unprotect(SettingsStore.Default.Current.Dev.ProtectedWebhook) ?? "")
		};
		hook.SetResourceReference(Control.ForegroundProperty, "TextBrush");
		hook.SetResourceReference(PasswordBox.CaretBrushProperty, "AccentBrush");
		AutomationProperties.SetName(hook, "Webhook link");
		StackPanel channel = Stack(Txt("Channel", "H2"),
			Note("In Discord, open the channel's settings, then Integrations, Webhooks, New Webhook, Copy Webhook URL. Anyone with this link can post there, so it's only saved on this PC, encrypted, and never published."),
			Label("WEBHOOK LINK", 14.0), Boxed(hook));
		Build();
		return Stack(Card(channel), Below(Card(form)));

		void Build()
		{
			form.Children.Clear();
			form.Children.Add(Txt("Post to Discord", "H2"));
			form.Children.Add(Label("START FROM", 14.0));
			WrapPanel starts = new WrapPanel();
			AppConfig c = AppConfig.Current;
			starts.Children.Add(Small("New update", () => Use(new DiscordPost($"🚀 Artemis Tweaks {AppVersion.Current} is out!", "**What's new**\n• \n• \n• \n\nOpen Artemis Tweaks and it will offer you the update.", "", "", "", PingEveryone: false))));
			starts.Children.Add(Small("Premium & Ultimate", () => Use(new DiscordPost("💎 Artemis Tweaks Premium & Ultimate", $"**Premium** opens every page: ping reducer, keyboard & mouse, controller, macros, overclock & tuning, BIOS & power, debloat and more.\n\n**Ultimate** adds {TweakCatalog.All.Count((Tweak t) => t.MinTier == AccountTier.Ultimate)} tweaks nobody else gets.\n\nEvery change can be undone.", c.GetPremiumUrl, "Get it here", "", PingEveryone: false))));
			starts.Children.Add(Small("Event", () => Use(new DiscordPost("🎉 " + ((_draft.EventName.Length > 0) ? _draft.EventName : "Free event"), (_draft.EventTier.Length > 0) ? $"Everyone in this server gets **{_draft.EventTier}** for free from {Nice(_draft.EventFrom)} to {Nice(_draft.EventUntil)}.\n\nJust open Artemis Tweaks and sign in with Discord." : "Set up the event on the Events tab first, then click this again.", "", "", "", PingEveryone: false))));
			starts.Children.Add(Small("Maintenance", () => Use(new DiscordPost("🔧 Artemis Tweaks is paused for a bit", (_draft.MaintenanceText.Length > 0) ? _draft.MaintenanceText : "We're working on something. Your tweaks stay as they are, and Restore & undo still works.", "", "", "", PingEveryone: false))));
			starts.Children.Add(Small("Empty", () => Use(new DiscordPost("", "", "", "", "", PingEveryone: false))));
			form.Children.Add(starts);
			form.Children.Add(Field("TITLE", _post.Title, "Required", (string v) =>
			{
				_post = _post with { Title = v };
			}));
			form.Children.Add(Label("MESSAGE (**bold** and emoji work)", 14.0));
			Border text = Multi(_post.Text, "Message", (string v) =>
			{
				_post = _post with { Text = v };
			}, 0.0);
			text.Height = 170.0;
			((TextBox)text.Child).MaxLength = 3500;
			form.Children.Add(text);
			form.Children.Add(Field("LINK", _post.Link, "Optional https:// link", (string v) =>
			{
				_post = _post with { Link = v };
			}));
			form.Children.Add(Field("TEXT ABOVE THE LINK", _post.LinkText, "Get it here", (string v) =>
			{
				_post = _post with { LinkText = v };
			}));
			form.Children.Add(Field("PICTURE", _post.Image, "Optional https:// link to an image", (string v) =>
			{
				_post = _post with { Image = v };
			}));
			UIElement ping = Toggle("Ping @everyone", "Sends everyone in the server a notification.", _post.PingEveryone, (bool on) =>
			{
				_post = _post with { PingEveryone = on };
			});
			((FrameworkElement)ping).Margin = new Thickness(0.0, 18.0, 0.0, 0.0);
			form.Children.Add(ping);
			Button send = Small("Post to Discord", Send, "PrimaryButton");
			send.HorizontalAlignment = HorizontalAlignment.Left;
			send.Margin = new Thickness(0.0, 18.0, 0.0, 0.0);
			form.Children.Add(send);
		}

		void Use(DiscordPost post)
		{
			_post = post;
			Build();
		}

		async void Send()
		{
			string url = hook.Password.Trim();
			string problem = DiscordPost.IsWebhook(url) ? _post.Problem() : "Paste your channel's webhook link first. It starts with https://discord.com/api/webhooks/.";
			if (problem != null)
			{
				Ui.Toast(problem);
				return;
			}
			if (AccountService.RealTier != AccountTier.Owner || !(await Ui.ConfirmAsync("Post this to Discord?", _post.Title + "\n\n" + _post.Text + (_post.PingEveryone ? "\n\nThis pings @everyone." : ""), "Post", "Cancel", _post.PingEveryone)))
			{
				return;
			}
			Ui.Busy("Posting…");
			string error = null;
			try
			{
				await _post.SendAsync(url);
				SettingsStore.Default.Update((AppSettings c) =>
				{
					c.Dev.ProtectedWebhook = Dpapi.Protect(url);
				});
			}
			catch (Exception ex) when (ex is InvalidOperationException || ex is HttpRequestException || ex is TaskCanceledException)
			{
				error = ((ex is TaskCanceledException) ? "Discord took too long to answer. Check the channel before you try again." : ex.Message);
			}
			Ui.Busy(null);
			ActivityLog.Default.Add((error == null) ? "Posted to Discord" : "Discord post failed", error ?? _post.Title, error == null);
			if (error == null)
			{
				Ui.Toast("Posted to Discord.", ToastKind.Success);
			}
			else
			{
				await Ui.ConfirmAsync("Couldn't post", error, "OK", "");
			}
		}
	}

	// ---------- Stats: real numbers from GitHub

	private UIElement StatsTab()
	{
		StackPanel body = Stack(Txt("Downloads", "H2"), Note("Counted by GitHub. Updates count too, so one person can be in here several times. There's no tracking inside the app."));
		StackPanel rows = Stack(Txt("Loading…", "Body"));
		rows.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
		body.Children.Add(rows);
		StackPanel setup = Stack(Txt("Your setup", "H2"),
			Item("Tweaks in the app", $"{TweakCatalog.All.Count} in total, {TweakCatalog.All.Count((Tweak t) => Plan(t) == AccountTier.Free)} Free, {TweakCatalog.All.Count((Tweak t) => Plan(t) == AccountTier.Ultimate)} Ultimate only"),
			Item("Tweaks you changed", $"{_draft.Permissions.Tweaks.Count} moved to another plan, {_draft.Permissions.Off.Count} paused"),
			Item("People", $"{_draft.Gifts.Count((RemoteGift g) => Bonus.StillOn(g.Until, DateTime.Now))} active gifts, {_draft.Blocked.Count} blocked, {_draft.Owners.Count} owner{((_draft.Owners.Count == 1) ? "" : "s")}"));
		Load();
		return Stack(Card(body), Below(Card(setup)));

		async void Load()
		{
			try
			{
				using HttpResponseMessage resp = await Updater.Http.GetAsync("https://api.github.com/repos/" + AccountService.BuiltInRepo + "/releases?per_page=100");
				resp.EnsureSuccessStatusCode();
				using JsonDocument doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
				List<(string Tag, DateTime When, bool Test, long Count)> found = new List<(string, DateTime, bool, long)>();
				foreach (JsonElement r in doc.RootElement.EnumerateArray())
				{
					long n = r.GetProperty("assets").EnumerateArray().Where((JsonElement a) => (a.GetProperty("name").GetString() ?? "").EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).Sum((JsonElement a) => a.GetProperty("download_count").GetInt64());
					DateTime when = ((r.GetProperty("published_at").ValueKind == JsonValueKind.String) ? r.GetProperty("published_at").GetDateTime().ToLocalTime() : DateTime.Now);
					found.Add((r.GetProperty("tag_name").GetString(), when, r.GetProperty("prerelease").GetBoolean(), n));
				}
				rows.Children.Clear();
				TextBlock total = Stat();
				total.Text = found.Sum(((string Tag, DateTime When, bool Test, long Count) f) => f.Count).ToString("N0");
				rows.Children.Add(Txt("TOTAL", "Label"));
				rows.Children.Add(total);
				long most = Math.Max(1L, found.Select(((string Tag, DateTime When, bool Test, long Count) f) => f.Count).DefaultIfEmpty(1L).Max());
				foreach (var f in found)
				{
					TextBlock n = Txt(f.Count.ToString("N0"), "H2", 14.0);
					rows.Children.Add(Item(f.Tag + (f.Test ? " (test build)" : ""), f.When.ToString("d MMM yyyy"), n));
					Border bar = new Border
					{
						Height = 4.0,
						CornerRadius = new CornerRadius(2.0),
						HorizontalAlignment = HorizontalAlignment.Left,
						Width = Math.Max(4.0, 420.0 * (double)f.Count / (double)most)
					};
					bar.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
					rows.Children.Add(bar);
				}
				if (found.Count == 0)
				{
					rows.Children.Add(Txt("No releases yet.", "Body"));
				}
			}
			catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException)
			{
				rows.Children.Clear();
				rows.Children.Add(Txt("Couldn't get the numbers from GitHub right now. Open this tab again later.", "Body"));
			}
		}
	}

	// ---------- History: go back to older settings, or keep a copy

	private UIElement HistoryTab()
	{
		StackPanel rows = Stack(Txt("Loading…", "Body"));
		rows.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
		StackPanel past = Stack(Txt("Earlier versions", "H2"), Note("Load one to bring those settings back into this page. Nothing changes for anyone until you publish."), rows);
		WrapPanel files = new WrapPanel
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		files.Children.Add(Small("Save a copy", Save));
		files.Children.Add(Small("Load a copy", Open));
		StackPanel copy = Stack(Txt("Backup file", "H2"), Note("Keep a copy of the settings on this page, including changes you haven't published."), files);
		Load();
		return Stack(Card(past), Below(Card(copy)));

		async void Load()
		{
			try
			{
				List<(string Sha, DateTime When, string Name)> list = await RemoteConfigStore.Default.HistoryAsync(AccountService.BuiltInRepo);
				rows.Children.Clear();
				if (list.Count == 0)
				{
					rows.Children.Add(Txt("Nothing has been published yet.", "Body"));
				}
				for (int i = 0; i < list.Count; i++)
				{
					var (sha, when, name) = list[i];
					rows.Children.Add(Item(name.Replace("Artemis settings v", "Version "), when.ToString("d MMM yyyy, HH:mm") + ((i == 0) ? "  (live now)" : ""), Small("Load", () => Bring(sha, name), "SecondaryButton", "Load " + name)));
				}
			}
			catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is InvalidOperationException || ex is KeyNotFoundException)
			{
				rows.Children.Clear();
				rows.Children.Add(Txt("Couldn't load the history: " + ex.Message, "Body"));
			}
		}

		async void Bring(string sha, string name)
		{
			try
			{
				await Replace(await RemoteConfigStore.Default.AtAsync(AccountService.BuiltInRepo, sha), name);
			}
			catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is InvalidOperationException)
			{
				Ui.Toast("Couldn't load it: " + ex.Message, ToastKind.Error);
			}
		}

		void Save()
		{
			SaveFileDialog dialog = new SaveFileDialog
			{
				FileName = "artemis-owner-settings.json",
				Filter = "Artemis settings (*.json)|*.json"
			};
			if (dialog.ShowDialog() == true)
			{
				try
				{
					File.WriteAllText(dialog.FileName, _draft.ToJson());
					Ui.Toast("Saved.", ToastKind.Success);
				}
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
				{
					Ui.Toast("Couldn't save it: " + ex.Message, ToastKind.Error);
				}
			}
		}

		async void Open()
		{
			OpenFileDialog dialog = new OpenFileDialog
			{
				Filter = "Artemis settings (*.json)|*.json"
			};
			if (dialog.ShowDialog() != true)
			{
				return;
			}
			try
			{
				await Replace(RemoteConfig.Parse(File.ReadAllText(dialog.FileName)), Path.GetFileName(dialog.FileName));
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
			{
				Ui.Toast("That file isn't a copy of these settings.", ToastKind.Error);
			}
		}
	}

	/// <summary>Puts older settings on the page as unpublished changes. The version stays the live one, so publishing still notices if someone else published.</summary>
	private async Task Replace(RemoteConfig config, string name)
	{
		if (Dirty && !(await Ui.ConfirmAsync("Replace your changes?", "Changes you haven't published are lost.", "Replace", "Cancel", danger: true)))
		{
			return;
		}
		config.Version = _draft.Version;
		_draft = config;
		ShowTab();
		Ui.Toast("Loaded " + name + ". Check it, then publish.", ToastKind.Success);
	}

	// ---------- what's about to change, for the publish question

	private string Changes()
	{
		Dictionary<string, string> names = new Dictionary<string, string>
		{
			["clientId"] = "Discord app", ["guildId"] = "Discord server", ["roles"] = "Discord roles", ["owners"] = "Owners", ["permissions"] = "Pages and tweaks",
			["blocked"] = "Blocked accounts", ["blockedNames"] = "Blocked accounts", ["gifts"] = "Gifts", ["eventName"] = "Event", ["eventTier"] = "Event", ["eventFrom"] = "Event", ["eventUntil"] = "Event",
			["announcement"] = "Announcement", ["announcementTitle"] = "Announcement", ["announcementButton"] = "Announcement", ["announcementUrl"] = "Announcement", ["announcementUntil"] = "Announcement", ["announcementFor"] = "Announcement",
			["maintenance"] = "Maintenance", ["maintenanceText"] = "Maintenance", ["premiumUrl"] = "Links", ["ultimateUrl"] = "Links", ["inviteUrl"] = "Links", ["zeroDelayRole"] = "Zero Delay", ["zeroDelayUrl"] = "Zero Delay",
			["minVersion"] = "Oldest version allowed", ["layout"] = "Layout question", ["noIntro"] = "Start-up animation", ["hideAssistant"] = "Assistant button"
		};
		JsonObject before = JsonNode.Parse(_published).AsObject();
		JsonObject after = JsonNode.Parse(_draft.ToJson()).AsObject();
		return string.Join("\n", after.Where((KeyValuePair<string, JsonNode> p) => (p.Value?.ToJsonString() ?? "") != (before[p.Key]?.ToJsonString() ?? "")).Select((KeyValuePair<string, JsonNode> p) => "•  " + names.GetValueOrDefault(p.Key, p.Key)).Distinct());
	}
}
