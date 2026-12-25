using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using IconTweaks.Core;

namespace IconTweaks.Views;

public sealed partial class OwnerPage : UserControl
{
	private RemoteConfig _draft = Start();

	private string _published = "";

	private string _tab = "Roles";

	private readonly TextBlock _version = Stat();

	private readonly TextBlock _access = Stat();

	private readonly TextBlock _status = Stat();

	private readonly WrapPanel _tabs = new WrapPanel
	{
		Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
	};

	private readonly ContentControl _body = new ContentControl
	{
		Margin = new Thickness(0.0, 12.0, 0.0, 0.0),
		Focusable = false
	};

	private readonly PasswordBox _token = new PasswordBox();

	private readonly CheckBox _remember;

	private readonly TextBlock _hint;

	private readonly Button _publish;

	private readonly Button _reload;

	private bool Dirty => _draft.ToJson() != _published;

	public OwnerPage()
	{
		_published = _draft.ToJson();
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 96.0)
		};
		StackPanel stackPanel2 = Row();
		stackPanel2.Children.Add(Txt("Owner panel", "H1"));
		Border border = Badge("OWNER", "AccentBrush", "OnAccentBrush");
		border.Margin = new Thickness(12.0, 6.0, 0.0, 0.0);
		stackPanel2.Children.Add(border);
		stackPanel.Children.Add(stackPanel2);
		TextBlock textBlock = Txt("Control who gets what in Artemis Tweaks. Changes stay on this page until you publish them, then every copy of the app picks them up the next time it opens.", "Body");
		textBlock.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		textBlock.MaxWidth = 680.0;
		textBlock.HorizontalAlignment = HorizontalAlignment.Left;
		stackPanel.Children.Add(textBlock);
		Border border2 = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(22.0, 18.0, 22.0, 18.0),
			Margin = new Thickness(0.0, 22.0, 0.0, 0.0)
		};
		border2.SetResourceReference(Border.BackgroundProperty, "HeroGradient");
		border2.SetResourceReference(Border.BorderBrushProperty, "HeroBorder");
		Grid grid = new Grid();
		AddStat(grid, 0, "PUBLISHED SETTINGS", _version);
		AddStat(grid, 1, "PAGES CHANGED", _access);
		AddStat(grid, 2, "APP STATUS", _status);
		border2.Child = grid;
		stackPanel.Children.Add(border2);
		string[] array = new string[11] { "Roles", "Access", "Tweaks", "Gifts", "Events", "Blocked", "Messages & links", "App", "Discord post", "Stats", "History" };
		foreach (string t in array)
		{
			RadioButton radioButton = new RadioButton
			{
				Content = t,
				Style = Res<Style>("FilterChip"),
				GroupName = "OwnerTabs",
				Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
				IsChecked = (t == _tab)
			};
			radioButton.Checked += delegate
			{
				_tab = t;
				ShowTab();
			};
			_tabs.Children.Add(radioButton);
		}
		stackPanel.Children.Add(_tabs);
		stackPanel.Children.Add(_body);
		StackPanel stackPanel3 = new StackPanel
		{
			Children = { (UIElement)Txt("Publish", "H2") }
		};
		TextBlock textBlock2 = Txt("Saves to github.com/" + AccountService.BuiltInRepo + " as artemis-config.json.", "Body", 12.5);
		textBlock2.Margin = new Thickness(0.0, 3.0, 0.0, 0.0);
		stackPanel3.Children.Add(textBlock2);
		stackPanel3.Children.Add(Label("GITHUB TOKEN (needs Contents: read & write on the repo)", 14.0));
		DockPanel dockPanel = new DockPanel();
		_remember = new CheckBox
		{
			Style = Res<Style>("BoxCheck"),
			Margin = new Thickness(12.0, 0.0, 6.0, 0.0),
			ToolTip = "Remember on this PC (encrypted)"
		};
		DockPanel.SetDock(_remember, Dock.Right);
		dockPanel.Children.Add(_remember);
		TextBlock textBlock3 = Txt("Remember", null, 12.5, "SubTextBrush");
		textBlock3.VerticalAlignment = VerticalAlignment.Center;
		textBlock3.Margin = new Thickness(14.0, 0.0, 0.0, 0.0);
		DockPanel.SetDock(textBlock3, Dock.Right);
		dockPanel.Children.Add(textBlock3);
		_token.Background = Brushes.Transparent;
		_token.BorderThickness = new Thickness(0.0);
		_token.VerticalContentAlignment = VerticalAlignment.Center;
		_token.SetResourceReference(Control.ForegroundProperty, "TextBrush");
		_token.SetResourceReference(PasswordBox.CaretBrushProperty, "AccentBrush");
		AutomationProperties.SetName(_token, "GitHub token");
		_token.PasswordChanged += delegate
		{
			Refresh();
		};
		dockPanel.Children.Add(Boxed(_token));
		stackPanel3.Children.Add(dockPanel);
		DockPanel dockPanel2 = new DockPanel
		{
			Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
		};
		StackPanel stackPanel4 = Row();
		TextBlock element = Txt("\ue898", "Icon", 13.0, "OnAccentBrush");
		stackPanel4.Children.Add(element);
		stackPanel4.Children.Add(new TextBlock
		{
			Text = "Publish to everyone",
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		});
		_publish = new Button
		{
			Style = Res<Style>("PrimaryButton"),
			Content = stackPanel4
		};
		AutomationProperties.SetName(_publish, "Publish to everyone");
		_publish.Click += Publish_Click;
		DockPanel.SetDock(_publish, Dock.Right);
		dockPanel2.Children.Add(_publish);
		_reload = new Button
		{
			Style = Res<Style>("SecondaryButton"),
			Content = "Reload published",
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		_reload.Click += Reload_Click;
		DockPanel.SetDock(_reload, Dock.Right);
		dockPanel2.Children.Add(_reload);
		_hint = Txt("", null, 12.5, "SubTextBrush");
		_hint.VerticalAlignment = VerticalAlignment.Center;
		_hint.TextWrapping = TextWrapping.Wrap;
		_hint.Margin = new Thickness(0.0, 0.0, 16.0, 0.0);
		dockPanel2.Children.Add(_hint);
		stackPanel3.Children.Add(dockPanel2);
		Border border3 = Card(stackPanel3);
		border3.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		stackPanel.Children.Add(border3);
		Content = new ScrollViewer
		{
			Style = Res<Style>("PageScroll"),
			Content = stackPanel
		};
		string text = Dpapi.Unprotect(SettingsStore.Default.Current.Dev.ProtectedGitHubToken);
		if (text != null)
		{
			_token.Password = text;
			_remember.IsChecked = true;
		}
		ShowTab();
	}

	private static RemoteConfig Start()
	{
		return RemoteConfigStore.Default.Latest?.Clone() ?? RemoteConfig.From(AppConfig.BuiltIn);
	}

	private void Refresh()
	{
		_version.Text = ((_draft.Version == 0) ? "None yet" : ("Version " + _draft.Version));
		_access.Text = ((_draft.Permissions.Pages.Count == 0) ? "None" : _draft.Permissions.Pages.Count.ToString());
		_status.Text = (_draft.Maintenance ? "Paused" : ((_draft.EventTier.Length > 0 && Bonus.StillOn(_draft.EventUntil, DateTime.Now)) ? "Event set" : "Running"));
		string text = _draft.Problem() ?? ((AppVersion.Parse(_draft.MinVersion)?.IsNewerThan(AppVersion.Current) ?? false) ? $"The oldest version allowed can't be higher than the one you're running ({AppVersion.Current})." : null) ?? ((!Dirty) ? "No changes to publish." : ((_token.Password.Trim().Length < 20) ? "Unpublished changes. Paste a GitHub token to publish them." : null));
		_hint.Text = text ?? "Ready to publish your changes.";
		_publish.IsEnabled = text == null;
	}

	private void ShowTab()
	{
		ContentControl body = _body;
		body.Content = _tab switch
		{
			"Access" => (object)AccessTab(), 
			"Tweaks" => TweaksTab(),
			"Gifts" => GiftsTab(),
			"Events" => EventsTab(),
			"App" => AppTab(),
			"Discord post" => DiscordTab(),
			"Stats" => StatsTab(),
			"History" => HistoryTab(),
			"Blocked" => BlockedTab(), 
			"Messages & links" => MessagesTab(), 
			_ => RolesTab(), 
		};
		Refresh();
	}

	private UIElement RolesTab()
	{
		RemoteRoles r = _draft.Roles;
		StackPanel stackPanel = new StackPanel();
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Discord roles", "H2"),
				(UIElement)Note("Each role in your server and what it unlocks. To copy an ID, turn on Developer Mode in Discord (Settings, Advanced), then right-click the role in Server Settings. If someone has several, the highest one counts."),
				(UIElement)RoleRow("OWNER", "AccentBrush", "OnAccentBrush", "Everything, plus this panel", r.Owner, (string v) =>
				{
					r.Owner = v;
				}),
				(UIElement)RoleRow("DEVELOPER", "WarnTintBrush", "WarnBrush", "Everything, Launch updates and Test features", r.Developer, (string v) =>
				{
					r.Developer = v;
				}),
				(UIElement)RoleRow("TESTER", "SuccessTintBrush", "SuccessBrush", "Optional: Ultimate plus Test features and test builds", r.Tester, (string v) =>
				{
					r.Tester = v;
				}),
				(UIElement)RoleRow("ULTIMATE", "AccentLineBrush", "AccentBrush", "Premium, plus any page you set to Ultimate", r.Ultimate, (string v) =>
				{
					r.Ultimate = v;
				}),
				(UIElement)RoleRow("PREMIUM", "AccentGradient", "OnAccentBrush", "All Premium pages", r.Premium, (string v) =>
				{
					r.Premium = v;
				}),
				(UIElement)RoleRow("FREE", "RaisedBrush", "SubTextBrush", "Free pages. Leave empty to give Free to everyone in the server", r.Free, (string v) =>
				{
					r.Free = v;
				})
			}
		};
		stackPanel.Children.Add(Card(child));
		StackPanel stackPanel2 = new StackPanel
		{
			Children = { (UIElement)Txt("Owners", "H2") }
		};
		Account current = AccountService.Current;
		stackPanel2.Children.Add(Note("Discord user IDs, separated by commas. The Owner role only works for these accounts." + ((current == null) ? "" : (" Yours is " + current.Id + "."))));
		stackPanel2.Children.Add(Field("OWNER USER IDS", string.Join(", ", _draft.Owners), "Discord user IDs", (string v) =>
		{
			_draft.Owners = Ids(v);
		}));
		stackPanel.Children.Add(Below(Card(stackPanel2)));
		StackPanel stackPanel3 = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Discord app and server", "H2"),
				(UIElement)Note("A wrong ID here stops everyone from signing in.")
			}
		};
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = new GridLength(20.0)
				},
				new ColumnDefinition()
			},
			Children = { (UIElement)Field("CLIENT ID", _draft.ClientId, "Discord client ID", (string v) =>
			{
				_draft.ClientId = v;
			}) }
		};
		FrameworkElement element = Field("SERVER ID", _draft.GuildId, "Discord server ID", (string v) =>
		{
			_draft.GuildId = v;
		});
		Grid.SetColumn(element, 2);
		grid.Children.Add(element);
		stackPanel3.Children.Add(grid);
		stackPanel.Children.Add(Below(Card(stackPanel3)));
		return stackPanel;
	}

	private UIElement AccessTab()
	{
		StackPanel stackPanel = new StackPanel();
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(20.0, 16.0, 20.0, 16.0)
		};
		stackPanel2.Children.Add(Txt("Lowest role for each page", "H2"));
		stackPanel2.Children.Add(Note("Higher roles include everything below them. Restore & undo and Settings are always open, so nobody gets stuck with a change."));
		WrapPanel quick = new WrapPanel
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		quick.Children.Add(Small("All back to normal", () => SetPages(null)));
		foreach (AccountTier t in new AccountTier[3] { AccountTier.Free, AccountTier.Premium, AccountTier.Ultimate })
		{
			quick.Children.Add(Small("All " + t, () => SetPages(t)));
		}
		stackPanel2.Children.Add(quick);
		stackPanel.Children.Add(stackPanel2);
		foreach (var item2 in Access.Adjustable)
		{
			string key = item2.Key;
			string item = item2.Title;
			Border border = new Border
			{
				Height = 1.0
			};
			border.SetResourceReference(Border.BackgroundProperty, "LineBrush");
			stackPanel.Children.Add(border);
			AccountTier usual = Access.DefaultForPage(key);
			AccountTier accountTier = ((_draft.Permissions.Pages.TryGetValue(key, out var value) && Enum.TryParse<AccountTier>(value, out var result) && RemoteConfig.Choices.Contains(result)) ? result : usual);
			DockPanel dockPanel = new DockPanel
			{
				Margin = new Thickness(20.0, 9.0, 12.0, 9.0)
			};
			StackPanel stackPanel3 = Row();
			stackPanel3.VerticalAlignment = VerticalAlignment.Center;
			DockPanel.SetDock(stackPanel3, Dock.Right);
			foreach (AccountTier t in RemoteConfig.Choices)
			{
				RadioButton radioButton = new RadioButton
				{
					Content = t.ToString(),
					Style = Res<Style>("FilterChip"),
					GroupName = "Page" + key,
					IsChecked = (t == accountTier)
				};
				AutomationProperties.SetName(radioButton, item + ": " + t);
				radioButton.Checked += delegate
				{
					if (t == usual)
					{
						_draft.Permissions.Pages.Remove(key);
					}
					else
					{
						_draft.Permissions.Pages[key] = t.ToString();
					}
					Refresh();
				};
				stackPanel3.Children.Add(radioButton);
			}
			dockPanel.Children.Add(stackPanel3);
			StackPanel stackPanel4 = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel4.Children.Add(Txt(item, "H2", 14.0));
			stackPanel4.Children.Add(Txt("Normally " + usual, "Body", 12.0));
			dockPanel.Children.Add(stackPanel4);
			stackPanel.Children.Add(dockPanel);
		}
		Border border2 = Card(stackPanel);
		border2.Padding = new Thickness(0.0);
		return border2;
	}

	private void SetPages(AccountTier? tier)
	{
		_draft.Permissions.Pages.Clear();
		if (tier.HasValue)
		{
			foreach (var page in Access.Adjustable.Where(((string Key, string Title) p) => Access.DefaultForPage(p.Key) != tier.Value))
			{
				_draft.Permissions.Pages[page.Key] = tier.Value.ToString();
			}
		}
		ShowTab();
	}

	private UIElement BlockedTab()
	{
		StackPanel stackPanel = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Blocked accounts", "H2"),
				(UIElement)Note("Blocked Discord accounts can't use Artemis Tweaks, whatever roles they have. Undo still works for them, and owners can't be blocked.")
			}
		};
		StackPanel list = new StackPanel
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		TextBox box = Input("", "Discord user ID to block");
		TextBox who = Input("", "Name for the blocked account");
		Button button = new Button
		{
			Style = Res<Style>("SecondaryButton"),
			Content = "Block",
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		};
		button.Click += delegate
		{
			List<string> list2 = Ids(box.Text);
			if (list2.Count == 0 || list2.Any((string i) => i.Length < 15 || i.Length > 21 || !i.All(char.IsAsciiDigit)))
			{
				Ui.Toast("Enter a Discord user ID, 15 to 21 digits.");
			}
			else if (list2.Any(_draft.Owners.Contains))
			{
				Ui.Toast("Owners can't be blocked.");
			}
			else
			{
				_draft.Blocked = _draft.Blocked.Concat(list2).Distinct().ToList();
				if (who.Text.Trim().Length > 0)
				{
					foreach (string id in list2)
					{
						_draft.BlockedNames[id] = who.Text.Trim();
					}
				}
				box.Text = "";
				who.Text = "";
				Show();
			}
		};
		stackPanel.Children.Add(Label("BLOCK AN ACCOUNT", 16.0));
		DockPanel dockPanel = new DockPanel();
		DockPanel.SetDock(button, Dock.Right);
		dockPanel.Children.Add(button);
		dockPanel.Children.Add(Boxed(box));
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(Label("NAME OR REASON (optional, your settings file is public)", 14.0));
		stackPanel.Children.Add(Boxed(who));
		stackPanel.Children.Add(list);
		Show();
		return Card(stackPanel);
		void Show()
		{
			list.Children.Clear();
			if (_draft.Blocked.Count == 0)
			{
				list.Children.Add(Txt("No one is blocked.", "Body"));
			}
			foreach (string id in _draft.Blocked)
			{
				DockPanel dockPanel2 = new DockPanel
				{
					Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
				};
				Button button2 = new Button
				{
					Style = Res<Style>("SecondaryButton"),
					Content = "Unblock"
				};
				AutomationProperties.SetName(button2, "Unblock " + id);
				button2.Click += delegate
				{
					_draft.Blocked.Remove(id);
					_draft.BlockedNames.Remove(id);
					Show();
				};
				DockPanel.SetDock(button2, Dock.Right);
				dockPanel2.Children.Add(button2);
				TextBlock textBlock = Txt(_draft.BlockedNames.TryGetValue(id, out var name) ? (name + "  (" + id + ")") : id, null, 13.5, "TextBrush");
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				dockPanel2.Children.Add(textBlock);
				list.Children.Add(dockPanel2);
			}
			Refresh();
		}
	}

	private UIElement MessagesTab()
	{
		StackPanel stackPanel = new StackPanel();
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Announcement", "H2"),
				(UIElement)Note("Shown once to everyone the next time they open the app. Leave empty for none."),
				(UIElement)Multi(_draft.Announcement, "Announcement", (string v) =>
				{
					_draft.Announcement = v;
				})
			}
		};
		child.Children.Add(Field("TITLE", _draft.AnnouncementTitle, "Announcement", (string v) =>
		{
			_draft.AnnouncementTitle = v;
		}));
		child.Children.Add(Label("WHO SEES IT", 14.0));
		child.Children.Add(Chips("AnnounceFor", _draft.AnnouncementFor, new (string, string)[3] { ("", "Everyone"), ("Free", "Free users"), ("Paid", "Premium and up") }, (string v) =>
		{
			_draft.AnnouncementFor = v;
			Refresh();
		}));
		child.Children.Add(Field("BUTTON (optional)", _draft.AnnouncementButton, "Like Get Ultimate", (string v) =>
		{
			_draft.AnnouncementButton = v;
		}));
		child.Children.Add(Field("BUTTON LINK", _draft.AnnouncementUrl, "https://", (string v) =>
		{
			_draft.AnnouncementUrl = v;
		}));
		child.Children.Add(Field("LAST DAY TO SHOW IT", _draft.AnnouncementUntil, "Empty for no end, or like 2027-01-31", (string v) =>
		{
			_draft.AnnouncementUntil = v;
		}));
		stackPanel.Children.Add(Card(child));
		StackPanel stackPanel2 = new StackPanel();
		DockPanel dockPanel = new DockPanel();
		CheckBox toggle = new CheckBox
		{
			Style = Res<Style>("ToggleSwitch"),
			IsChecked = _draft.Maintenance
		};
		AutomationProperties.SetName(toggle, "Maintenance mode");
		toggle.Click += delegate
		{
			_draft.Maintenance = toggle.IsChecked == true;
			Refresh();
		};
		DockPanel.SetDock(toggle, Dock.Right);
		dockPanel.Children.Add(toggle);
		StackPanel stackPanel3 = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 20.0, 0.0)
		};
		stackPanel3.Children.Add(Txt("Maintenance mode", "H2"));
		stackPanel3.Children.Add(Note("Pauses the app for everyone except owners. Restore & undo and Settings keep working."));
		dockPanel.Children.Add(stackPanel3);
		stackPanel2.Children.Add(dockPanel);
		stackPanel2.Children.Add(Label("MESSAGE PEOPLE SEE WHILE IT'S PAUSED", 14.0));
		stackPanel2.Children.Add(Multi(_draft.MaintenanceText, "Maintenance message", (string v) =>
		{
			_draft.MaintenanceText = v;
		}, 0.0));
		stackPanel.Children.Add(Below(Card(stackPanel2)));
		StackPanel child2 = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Links", "H2"),
				(UIElement)Note("Leave one empty to use the link built into the app."),
				(UIElement)Field("GET PREMIUM", _draft.PremiumUrl, AppConfig.BuiltIn.GetPremiumUrl, (string v) =>
				{
					_draft.PremiumUrl = v;
				}),
				(UIElement)Field("GET ULTIMATE", _draft.UltimateUrl, "Same as Get Premium", (string v) =>
				{
					_draft.UltimateUrl = v;
				}),
				(UIElement)Field("DISCORD INVITE", _draft.InviteUrl, AppConfig.BuiltIn.DiscordInviteUrl, (string v) =>
				{
					_draft.InviteUrl = v;
				})
			}
		};
		stackPanel.Children.Add(Below(Card(child2)));
		StackPanel zeroDelay = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("Zero Delay app", "H2"),
				(UIElement)Note("The separate Zero Delay app unlocks for this Discord role (your \"0 Delay Tweaks Buyer\" role). Developers and owners can always use it. Leave the role empty to keep the app locked for everyone else."),
				(UIElement)Field("ZERO DELAY ROLE ID", _draft.ZeroDelayRole, "Right-click the role in Discord > Copy Role ID", (string v) =>
				{
					_draft.ZeroDelayRole = v.Trim();
				}),
				(UIElement)Field("GET ZERO DELAY LINK", _draft.ZeroDelayUrl, "Empty sends people to your Discord", (string v) =>
				{
					_draft.ZeroDelayUrl = v.Trim();
				})
			}
		};
		stackPanel.Children.Add(Below(Card(zeroDelay)));
		return stackPanel;
	}

	private async void Publish_Click(object sender, RoutedEventArgs e)
	{
		if (AccountService.RealTier != AccountTier.Owner)
		{
			return;
		}
		string token = _token.Password.Trim();
		string text = AccountService.Current?.Id;
		bool flag = text != null && !_draft.Owners.Contains(text);
		if (flag)
		{
			flag = !(await Ui.ConfirmAsync("Remove yourself as owner?", "Your Discord ID isn't in the owner list, so you'll lose this panel as soon as you publish.", "Remove me", "Cancel", danger: true));
		}
		if (flag)
		{
			return;
		}
		string text2 = (_draft.Maintenance ? "This pauses Artemis Tweaks for everyone except owners.\n\n" : "");
		if (await Ui.ConfirmAsync("Publish these settings?", text2 + "You're changing:\n" + Changes() + "\n\nEvery copy of Artemis Tweaks uses this the next time it opens.", "Publish", "Cancel", _draft.Maintenance))
		{
			SettingsStore.Default.Update((AppSettings c) =>
			{
				c.Dev.ProtectedGitHubToken = ((_remember.IsChecked == true) ? Dpapi.Protect(token) : null);
			});
			Ui.Busy("Publishing…");
			string error = null;
			try
			{
				RemoteConfig remoteConfig = await RemoteConfigStore.Default.PublishAsync(AccountService.BuiltInRepo, _draft, token);
				Use(remoteConfig);
				AppConfig.Use(remoteConfig);
				ActivityLog.Default.Add("Published owner settings", "Version " + remoteConfig.Version, ok: true);
			}
			catch (Exception ex) when (ex is InvalidOperationException || ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is JsonException)
			{
				error = ((ex is TaskCanceledException) ? "GitHub took too long to answer. Check your connection, then click Reload published to see whether it went through." : ex.Message);
			}
			Ui.Busy(null);
			if (error != null)
			{
				ActivityLog.Default.Add("Publish failed", error, ok: false);
				await Ui.ConfirmAsync("Couldn't publish", error, "OK", "");
			}
			else
			{
				Ui.Toast("Published settings version " + _draft.Version + ".", ToastKind.Success);
				await AccountService.RefreshAsync();
				AccountService.RaiseChanged();
			}
		}
	}

	private async void Reload_Click(object sender, RoutedEventArgs e)
	{
		bool flag = Dirty;
		if (flag)
		{
			flag = !(await Ui.ConfirmAsync("Discard your changes?", "This loads the settings that are live now. Changes you haven't published are lost.", "Discard", "Keep editing", danger: true));
		}
		if (!flag)
		{
			_reload.IsEnabled = false;
			RemoteConfig remoteConfig = await RemoteConfigStore.Default.LoadAsync(AccountService.BuiltInRepo);
			_reload.IsEnabled = true;
			Use(remoteConfig ?? Start());
			if (remoteConfig == null)
			{
				Ui.Toast("Couldn't reach GitHub, so these are the last settings this PC saw.");
				return;
			}
			AppConfig.Use(remoteConfig);
			Ui.Toast("Loaded settings version " + remoteConfig.Version + ".", ToastKind.Success);
		}
	}

	private void Use(RemoteConfig config)
	{
		_draft = config.Clone();
		_published = _draft.ToJson();
		ShowTab();
	}

	private static T Res<T>(string key)
	{
		return (T)Application.Current.FindResource(key);
	}

	private static StackPanel Row()
	{
		return new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
	}

	private static List<string> Ids(string text)
	{
		return text.Split(new char[5] { ',', ' ', '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
	}

	private static TextBlock Txt(string text, string? style, double size = 0.0, string? color = null)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text
		};
		if (style != null)
		{
			textBlock.Style = Res<Style>(style);
		}
		if (size > 0.0)
		{
			textBlock.FontSize = size;
		}
		if (color != null)
		{
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, color);
		}
		return textBlock;
	}

	private static TextBlock Note(string text)
	{
		TextBlock textBlock = Txt(text, "Body", 12.5);
		textBlock.Margin = new Thickness(0.0, 3.0, 0.0, 0.0);
		return textBlock;
	}

	private static TextBlock Label(string text, double top)
	{
		TextBlock textBlock = Txt(text, "Label");
		textBlock.Margin = new Thickness(0.0, top, 0.0, 6.0);
		return textBlock;
	}

	private static TextBlock Stat()
	{
		TextBlock textBlock = new TextBlock();
		textBlock.FontSize = 22.0;
		textBlock.FontWeight = FontWeights.SemiBold;
		textBlock.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		textBlock.FontFamily = Res<FontFamily>("UiFont");
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
		return textBlock;
	}

	private static void AddStat(Grid grid, int column, string label, TextBlock value)
	{
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(Txt(label, "Label", 0.0, "AccentSoftBrush"));
		stackPanel.Children.Add(value);
		Grid.SetColumn(stackPanel, column);
		grid.Children.Add(stackPanel);
	}

	private static Border Card(UIElement child)
	{
		return new Border
		{
			Style = Res<Style>("Card"),
			Padding = new Thickness(22.0, 20.0, 22.0, 20.0),
			Child = child
		};
	}

	private static Border Below(Border card)
	{
		card.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		return card;
	}

	private static Border Badge(string text, string back, string fore)
	{
		Border border = new Border();
		border.Style = Res<Style>("Badge");
		border.Child = Txt(text, "BadgeText", 0.0, fore);
		border.SetResourceReference(Border.BackgroundProperty, back);
		return border;
	}

	private static Border Boxed(Control input, double height = 38.0)
	{
		Border b = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			Height = height,
			Child = input
		};
		b.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		b.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
		b.SetBinding(UIElement.IsEnabledProperty, new Binding("IsEnabled")
		{
			Source = input
		});
		input.IsKeyboardFocusWithinChanged += delegate
		{
			b.SetResourceReference(Border.BorderBrushProperty, input.IsKeyboardFocusWithin ? "AccentBrush" : "LineBrush");
		};
		return b;
	}

	private static TextBox Input(string value, string name)
	{
		TextBox textBox = new TextBox();
		textBox.Text = value;
		textBox.Background = Brushes.Transparent;
		textBox.BorderThickness = new Thickness(0.0);
		textBox.FontSize = 13.0;
		textBox.VerticalContentAlignment = VerticalAlignment.Center;
		textBox.FontFamily = Res<FontFamily>("TextFont");
		textBox.SetResourceReference(Control.ForegroundProperty, "TextBrush");
		textBox.SetResourceReference(TextBoxBase.CaretBrushProperty, "AccentBrush");
		AutomationProperties.SetName(textBox, name);
		return textBox;
	}

	private FrameworkElement Field(string label, string value, string hint, Action<string> changed)
	{
		return new StackPanel
		{
			Children = 
			{
				(UIElement)Label(label, 14.0),
				(UIElement)WithHint(Input(value, label), hint, changed)
			}
		};
	}

	private FrameworkElement WithHint(TextBox box, string hint, Action<string> changed)
	{
		Border element = Boxed(box);
		TextBlock ghost = Txt(hint, null, 13.0, "MutedBrush");
		ghost.IsHitTestVisible = false;
		ghost.VerticalAlignment = VerticalAlignment.Center;
		ghost.TextTrimming = TextTrimming.CharacterEllipsis;
		ghost.Margin = new Thickness(15.0, 0.0, 12.0, 0.0);
		ghost.Visibility = ((box.Text.Length != 0) ? Visibility.Collapsed : Visibility.Visible);
		box.TextChanged += delegate
		{
			ghost.Visibility = ((box.Text.Length != 0) ? Visibility.Collapsed : Visibility.Visible);
			changed(box.Text.Trim());
			Refresh();
		};
		return new Grid
		{
			Children = 
			{
				(UIElement)element,
				(UIElement)ghost
			}
		};
	}

	private FrameworkElement RoleRow(string name, string back, string fore, string what, string id, Action<string> changed)
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0),
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(110.0)
				},
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = new GridLength(230.0)
				}
			}
		};
		Border border = Badge(name, back, fore);
		border.Margin = new Thickness(0.0);
		border.HorizontalAlignment = HorizontalAlignment.Left;
		grid.Children.Add(border);
		TextBlock textBlock = Txt(what, "Body", 12.5);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.Margin = new Thickness(0.0, 0.0, 16.0, 0.0);
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		FrameworkElement element = WithHint(Input(id, name + " role ID"), "Not used", changed);
		Grid.SetColumn(element, 2);
		grid.Children.Add(element);
		return grid;
	}

	private Border Multi(string value, string name, Action<string> changed, double top = 14.0)
	{
		TextBox t = Input(value, name);
		t.AcceptsReturn = true;
		t.TextWrapping = TextWrapping.Wrap;
		t.MaxLength = 500;
		t.VerticalContentAlignment = VerticalAlignment.Top;
		t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		t.TextChanged += delegate
		{
			changed(t.Text.Trim());
			Refresh();
		};
		Border border = Boxed(t, 84.0);
		border.Padding = new Thickness(10.0, 6.0, 10.0, 6.0);
		border.Margin = new Thickness(0.0, top, 0.0, 0.0);
		return border;
	}
}
