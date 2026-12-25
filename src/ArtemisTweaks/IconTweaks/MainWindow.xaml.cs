using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IconTweaks.Core;
using IconTweaks.Views;

namespace IconTweaks;

public partial class MainWindow : Window, IComponentConnector
{
	private readonly Dictionary<string, UserControl> _pages = new Dictionary<string, UserControl>();

	private readonly DispatcherTimer _toastTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(3.6)
	};

	private TaskCompletionSource<bool>? _dialog;

	private readonly HashSet<string> _builtLocked = new HashSet<string>();

	private readonly Dictionary<RadioButton, string> _navTitles = new Dictionary<RadioButton, string>();

	private TextBlock? _devLabel;

	private RadioButton? _navLaunch;

	private RadioButton? _navTest;

	private RadioButton? _navOwner;

	private AssistantPage? _popAssistant;

	private bool _assistantOpen;

	private UpdateInfo? _pendingUpdate;

	private string _current = "Home";

	private string _beforeSearch = "Home";

	public FrameworkElement Root => RootGrid;

	public MainWindow()
	{
		InitializeComponent();
		if (FindSidebar()?.Children[0] is StackPanel { Children: var children } && children[0] is Image image)
		{
			image.Width = (image.Height = 50.0);
			image.Margin = new Thickness(-6.0, -6.0, -6.0, -6.0);
		}
		DataContext = AppState.Instance;
		BuildNav(SettingsStore.Default.Current.LayoutMode);
		Task.Run((Action)GpuTuning.ResetOnLaunch);
		Rect workArea = SystemParameters.WorkArea;
		Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 40.0));
		Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - 40.0));
		bool isElevated = Admin.IsElevated;
		AdminBanner.Visibility = (isElevated ? Visibility.Collapsed : Visibility.Visible);
		AdminDot.Fill = (Brush)FindResource(isElevated ? "SuccessBrush" : "WarnBrush");
		AdminText.Text = (isElevated ? "Administrator" : "Limited mode");
		AdminText.ToolTip = (isElevated ? "Running as administrator: every tweak can be changed." : "Not running as administrator: system-wide tweaks are locked.");
		Version version = Assembly.GetExecutingAssembly().GetName().Version;
		VersionText.Text = (((object)version == null) ? "v1.0" : $"v{version.Major}.{version.Minor}.{version.Build}");
		_toastTimer.Tick += delegate
		{
			HideToast();
		};
		SourceInitialized += delegate
		{
			ApplyWindowFrame();
		};
		StateChanged += delegate
		{
			OnStateChanged();
		};
		PreviewKeyDown += Window_PreviewKeyDown;
		Loaded += async delegate
		{
			await Intro.Finished;
			await ShowLayoutPickerAsync();
			Task refresh = AppState.Instance.RefreshAllAsync();
			await AccountService.LoadPublishedAsync();
			bool flag = AccountService.SignedIn;
			string text = null;
			if (flag)
			{
				text = await AccountService.RefreshAsync();
				flag = text != null;
			}
			if (flag)
			{
				ShowToast(text, ToastKind.Info);
			}
			await refresh;
			await OfferToFinishGameModeAsync();
			await ShowAnnouncementAsync();
			if ((SettingsStore.Default.Current.AutoCheckUpdates || AccountService.Outdated) && AppConfig.Current.UpdatesReady)
			{
				await CheckForUpdatesAsync(manual: false);
			}
		};
		AccountService.Changed += () =>
		{
			Dispatcher.Invoke(OnAccountChanged);
		};
		Themes.Changed += () =>
		{
			Dispatcher.Invoke(UpdateAccountUi);
		};
		Backgrounds.Changed += () =>
		{
			Dispatcher.Invoke(ApplyBackground);
		};
		ApplyBackground();
		SettingsStore.Default.Changed += () =>
		{
			Dispatcher.Invoke(UpdateAccountUi);
		};
		UpdateAccountUi();
		Navigate("Home");
	}

	private DockPanel? FindSidebar()
	{
		DependencyObject dependencyObject = Nav;
		while (dependencyObject != null && (!(dependencyObject is DockPanel { Children: { Count: >0 } children }) || !(children[0] is StackPanel { Children: { Count: >0 } children2 }) || !(children2[0] is Image)))
		{
			dependencyObject = LogicalTreeHelper.GetParent(dependencyObject);
		}
		return dependencyObject as DockPanel;
	}

	internal void ApplyBackground()
	{
		AppSettings current = SettingsStore.Default.Current;
		ShowBackground(current.BackgroundImage, current.BackgroundDim, current.BackgroundBlur);
	}

	internal void ShowBackground(string? path, double dim, int blur)
	{
		BitmapSource bitmapSource = ((path == null) ? null : Backgrounds.Load(path, (int)Math.Min(3840.0, SystemParameters.PrimaryScreenWidth * 1.5)));
		bool flag = bitmapSource != null;
		BackgroundImage.Source = bitmapSource;
		Image backgroundImage = BackgroundImage;
		Visibility visibility = (BackgroundShade.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible));
		Visibility visibility3 = visibility;
		backgroundImage.Visibility = visibility3;
		BackgroundShade.Opacity = Math.Clamp(dim, 0.0, 0.9);
		BackgroundImage.Effect = ((blur > 0) ? new BlurEffect
		{
			Radius = blur,
			RenderingBias = RenderingBias.Performance
		} : null);
		BackgroundImage.Margin = new Thickness(-blur * 2);
		Themes.SetTranslucent(flag);
	}

	private void OnAccountChanged()
	{
		UpdateAccountUi();
		foreach (string item in _pages.Keys.ToList())
		{
			if (_builtLocked.Contains(item) || !AccountService.CanOpen(item))
			{
				_pages.Remove(item);
				_builtLocked.Remove(item);
			}
		}
		if (!_pages.ContainsKey(_current))
		{
			string current2 = _current;
			PageHost.Content = null;
			Navigate((Access.IsStaffPage(current2) && !AccountService.CanOpen(current2)) ? "Home" : current2);
		}
	}

	private void UpdateAccountUi()
	{
		Account current = AccountService.Current;
		AssistantFab.Visibility = (AppConfig.Current.HideAssistant ? Visibility.Collapsed : Visibility.Visible);
		SignInButton.Visibility = (((object)current != null) ? Visibility.Collapsed : Visibility.Visible);
		AccountPanel.Visibility = (((object)current == null) ? Visibility.Collapsed : Visibility.Visible);
		if ((object)current != null)
		{
			AccountName.Text = current.Name;
			AvatarInitial.Text = ((current.Name.Length > 0) ? current.Name.Substring(0, 1).ToUpperInvariant() : "?");
			string avatarUrl = current.AvatarUrl;
			if (avatarUrl != null)
			{
				try
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.UriSource = new Uri(avatarUrl);
					bitmapImage.DecodePixelWidth = 64;
					bitmapImage.EndInit();
					AvatarImage.Fill = new ImageBrush(bitmapImage)
					{
						Stretch = Stretch.UniformToFill
					};
					AvatarImage.Visibility = Visibility.Visible;
				}
				catch (Exception ex) when (((ex is UriFormatException || ex is NotSupportedException) ? 1 : 0) != 0)
				{
					AvatarImage.Visibility = Visibility.Collapsed;
				}
			}
			else
			{
				AvatarImage.Visibility = Visibility.Collapsed;
			}
			AccountTier realTier = AccountService.RealTier;
			AccountTier tier = AccountService.Tier;
			(TierText.Text, TierText.Foreground, TierBadge.Background) = realTier switch
			{
				AccountTier.Owner => ("OWNER", (Brush)FindResource("OnAccentBrush"), (Brush)FindResource("AccentBrush")), 
				AccountTier.Ultimate => ("ULTIMATE", (Brush)FindResource("AccentBrush"), (Brush)FindResource("AccentLineBrush")), 
				AccountTier.Developer => ("DEVELOPER", (Brush)FindResource("WarnBrush"), (Brush)FindResource("WarnTintBrush")), 
				AccountTier.Tester => ("TESTER", (Brush)FindResource("SuccessBrush"), (Brush)FindResource("SuccessTintBrush")), 
				AccountTier.Premium => ("PREMIUM", (Brush)FindResource("OnAccentBrush"), (Brush)FindResource("AccentGradient")), 
				AccountTier.Free => ("FREE", (Brush)FindResource("SubTextBrush"), (Brush)FindResource("RaisedBrush")), 
				_ => ("NO ROLE", (Brush)FindResource("DangerBrush"), (Brush)FindResource("DangerTintBrush")), 
			};
			if (tier != realTier)
			{
				TextBlock tierText3 = TierText;
				tierText3.Text = tierText3.Text + " · VIEWING AS " + tier.ToString().ToUpperInvariant();
			}
		}
		bool flag = AccountService.IsUnlocked(Feature.LaunchUpdates);
		bool flag2 = AccountService.IsUnlocked(Feature.TestFeatures);
		if (_devLabel != null && _navLaunch != null && _navTest != null)
		{
			_devLabel.Text = (flag ? "DEVELOPER" : "TESTING");
			Visibility visibility = (_navTest.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible));
			Visibility visibility3 = visibility;
			_devLabel.Visibility = visibility3;
			_navLaunch.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			if (_navOwner != null)
			{
				_navOwner.Visibility = ((!AccountService.IsUnlocked(Feature.OwnerPanel)) ? Visibility.Collapsed : Visibility.Visible);
			}
		}
		Macros.Sync();
		foreach (RadioButton item in Nav.Children.OfType<RadioButton>())
		{
			string name = item.Name;
			int length = "Nav".Length;
			string page = name.Substring(length, name.Length - length);
			SetNavLock(item, AccountService.InMaintenance || AccountService.Outdated || AccountService.CanOpen(page) || Access.IsStaffPage(page) || !Access.ForPage(page).AtLeast(AccountTier.Premium), Access.ForPage(page));
		}
	}

	private void SetNavLock(RadioButton nav, bool unlocked, AccountTier required)
	{
		if (!_navTitles.TryGetValue(nav, out var value))
		{
			Dictionary<RadioButton, string> navTitles = _navTitles;
			string obj = (nav.Content as string) ?? "";
			string text = obj;
			navTitles[nav] = obj;
			value = text;
		}
		if (unlocked)
		{
			nav.Content = value;
			return;
		}
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = value,
			VerticalAlignment = VerticalAlignment.Center
		});
		Border border = new Border
		{
			CornerRadius = new CornerRadius(4.0),
			Padding = new Thickness(5.0, 0.0, 5.0, 1.0),
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			Background = (Brush)FindResource("RaisedBrush"),
			VerticalAlignment = VerticalAlignment.Center
		};
		Border border2 = border;
		TextBlock textBlock = new TextBlock();
		TextBlock textBlock2 = textBlock;
		textBlock2.Text = required switch
		{
			AccountTier.Ultimate => "ULT", 
			AccountTier.Developer => "DEV", 
			_ => "PRO", 
		};
		textBlock.FontSize = 9.5;
		textBlock.FontWeight = FontWeights.Bold;
		textBlock.Foreground = (Brush)FindResource("SubTextBrush");
		border2.Child = textBlock;
		stackPanel.Children.Add(border);
		nav.Content = stackPanel;
	}

	public async Task SignInAsync()
	{
		if (!AppConfig.Current.DiscordReady)
		{
			await ConfirmAsync("Discord sign-in isn't set up yet", "The developer still needs to add the Discord app and server IDs to Artemis Tweaks' config (see docs/SETUP-discord-and-updates.md). Everything else works without signing in.", "OK", "", danger: false);
			return;
		}
		using CancellationTokenSource cts = new CancellationTokenSource();
		Task<bool> waiting = ConfirmAsync("Sign in with Discord", "Your browser is opening Discord. Approve Artemis Tweaks there, then come back here.\n\nArtemis Tweaks only reads your name, avatar and your roles in our server.", "", "Cancel", danger: false);
		Task signIn = AccountService.SignInAsync(Ui.OpenUrl, cts.Token);
		if (await Task.WhenAny(signIn, waiting) == waiting)
		{
			cts.Cancel();
			try
			{
				await signIn;
				return;
			}
			catch
			{
				return;
			}
		}
		CloseDialog(result: false);
		try
		{
			await signIn;
			Account current = AccountService.Current;
			ActivityLog.Default.Add("Signed in", $"{current.Name} ({AccountService.RealTier})", ok: true);
			ShowToast(AccountService.RealTier switch
			{
				AccountTier.Owner => "Welcome, " + current.Name + "! The owner panel is unlocked.", 
				AccountTier.Ultimate => "Welcome, " + current.Name + "! Ultimate is unlocked.", 
				AccountTier.Developer => "Welcome, " + current.Name + "! Developer tools are unlocked.", 
				AccountTier.Tester => "Welcome, " + current.Name + "! Premium and tester tools are unlocked.", 
				AccountTier.Premium => "Welcome, " + current.Name + "! Premium is unlocked.", 
				AccountTier.Free => "Signed in as " + current.Name + ". You're on the free version.", 
				_ => AccountService.IsBlocked ? "This Discord account is blocked from Artemis Tweaks." : ("Signed in as " + current.Name + ", but your account doesn't have the Free role in our Discord server yet."), 
			}, (AccountService.RealTier != AccountTier.Guest) ? ToastKind.Success : ToastKind.Info);
		}
		catch (Exception ex)
		{
			ShowToast("Sign-in didn't finish: " + ex.Message, ToastKind.Error);
		}
	}

	private async void SignIn_Click(object sender, RoutedEventArgs e)
	{
		await SignInAsync();
	}

	private void Account_Click(object sender, MouseButtonEventArgs e)
	{
		AccountMenu.PlacementTarget = AccountPanel;
		AccountMenu.Placement = PlacementMode.Top;
		AccountMenu.IsOpen = true;
	}

	private async void RefreshAccount_Click(object sender, RoutedEventArgs e)
	{
		SetBusy("Checking your roles with Discord…");
		await AccountService.LoadPublishedAsync();
		string text = await AccountService.RefreshAsync();
		SetBusy(null);
		string text2 = text;
		if (text2 == null)
		{
			text2 = AccountService.RealTier switch
			{
				AccountTier.Owner => "You're the owner.", 
				AccountTier.Ultimate => "You're on the Ultimate version.", 
				AccountTier.Developer => "You're on the Developer version.", 
				AccountTier.Tester => "You're a Tester: Premium plus test builds.", 
				AccountTier.Premium => "You're on the Premium version.", 
				AccountTier.Free => "You're on the free version.", 
				_ => AccountService.IsBlocked ? "This Discord account is blocked from Artemis Tweaks." : "Discord says this account doesn't have the Free role in our server yet.", 
			};
		}
		ShowToast(text2, (text == null && AccountService.RealTier != AccountTier.Guest) ? ToastKind.Success : ToastKind.Info);
	}

	private async void SignOut_Click(object sender, RoutedEventArgs e)
	{
		if (await ConfirmAsync("Sign out?", "Artemis Tweaks locks again until you sign back in. Your tweaks stay as they are, and Restore & undo keeps working.", "Sign out", "Cancel", danger: false))
		{
			string text = AccountService.Current?.Name;
			AccountService.SignOut();
			ActivityLog.Default.Add("Signed out", text ?? "", ok: true);
			ShowToast("Signed out.", ToastKind.Success);
		}
	}

	public async Task CheckForUpdatesAsync(bool manual)
	{
		if (!AppConfig.Current.UpdatesReady)
		{
			if (manual)
			{
				ShowToast("Updates aren't set up yet: the developer still needs to add the GitHub repository to the config.", ToastKind.Info);
			}
			return;
		}
		bool getsTestBuilds = AccountService.GetsTestBuilds;
		try
		{
			_pendingUpdate = await Updater.CheckAsync(AppConfig.Current, getsTestBuilds);
			if ((object)_pendingUpdate == null)
			{
				UpdateBanner.Visibility = Visibility.Collapsed;
				if (manual)
				{
					ShowToast($"You're on the latest version ({AppVersion.Current}).", ToastKind.Success);
				}
				return;
			}
			UpdateText.Text = $"Artemis Tweaks {_pendingUpdate.Version}{(_pendingUpdate.IsPrerelease ? " (test build)" : "")} is available. You have {AppVersion.Current}.";
			UpdateBanner.Visibility = Visibility.Visible;
			if (manual)
			{
				ShowToast($"Version {_pendingUpdate.Version} is available.", ToastKind.Info);
			}
			else
			{
				await RecommendUpdateAsync(_pendingUpdate);
			}
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is HttpRequestException || ex is TaskCanceledException) ? 1 : 0) != 0)
		{
			if (manual)
			{
				ShowToast("Couldn't check for updates: " + ex.Message, ToastKind.Error);
			}
		}
	}

	internal async Task RecommendUpdateAsync(UpdateInfo update)
	{
		string text = Updater.PlainNotes(update.Notes);
		string text2 = (update.IsPrerelease ? $"A new test build for testers is ready. You have {AppVersion.Current}." : $"A new version of Artemis Tweaks is ready. You have {AppVersion.Current}.");
		if (await ConfirmAsync($"Update recommended: Artemis Tweaks {update.Version}", text2 + ((text.Length > 0) ? ("\n\n" + text) : "") + "\n\nUpdating takes a few seconds and keeps your tweaks and settings.", "Update now", "Later", danger: false))
		{
			await InstallUpdateAsync();
		}
	}

	private async void UpdateNotes_Click(object sender, RoutedEventArgs e)
	{
		bool flag = (object)_pendingUpdate != null;
		if (flag)
		{
			flag = await ConfirmAsync($"What's new in {_pendingUpdate.Version}", string.IsNullOrWhiteSpace(_pendingUpdate.Notes) ? "No notes for this version." : Updater.PlainNotes(_pendingUpdate.Notes, 1500), "Update now", "Later", danger: false);
		}
		if (flag)
		{
			await InstallUpdateAsync();
		}
	}

	private async void UpdateNow_Click(object sender, RoutedEventArgs e)
	{
		bool flag = (object)_pendingUpdate != null;
		if (flag)
		{
			flag = await ConfirmAsync($"Update to {_pendingUpdate.Version}?", "Artemis Tweaks downloads the new version, checks its fingerprint, then restarts. Your tweaks and settings are kept.", "Update now", "Later", danger: false);
		}
		if (flag)
		{
			await InstallUpdateAsync();
		}
	}

	private async Task InstallUpdateAsync()
	{
		UpdateInfo update = _pendingUpdate;
		UpdateNowButton.IsEnabled = false;
		try
		{
			SetBusy("Downloading the update…");
			string downloaded = await Updater.DownloadAsync(update, new Progress<double>((double p) =>
			{
				BusyText.Text = $"Downloading the update… {p:0}%";
			}));
			SetBusy("Installing…");
			ActivityLog.Default.Add("Updated", $"{AppVersion.Current} → {update.Version}", ok: true);
			Updater.InstallAndRestart(downloaded);
			Application.Current.Shutdown();
		}
		catch (Exception ex)
		{
			SetBusy(null);
			ActivityLog.Default.Add("Update failed", ex.Message, ok: false);
			ShowToast("The update didn't install: " + ex.Message, ToastKind.Error);
			UpdateNowButton.IsEnabled = true;
		}
	}

	private void BuildNav(string mode)
	{
		foreach (RadioButton item in Nav.Children.OfType<RadioButton>())
		{
			try
			{
				UnregisterName(item.Name);
			}
			catch
			{
			}
		}
		Nav.Children.Clear();
		_navTitles.Clear();
		Style navItem = (Style)FindResource("NavItem");
		Style navLabel = (Style)FindResource("NavLabel");
		if (string.Equals(mode, "Legacy", StringComparison.Ordinal))
		{
			Add("Home", "Home", 59407);
			Section("OPTIMIZE");
			Add("Gaming", "Gaming", 59388);
			Add("Profiles", "Game profiles", 59633);
			Add("Ping", "Ping reducer", 59137);
			Add("Performance", "Performance", 59717);
			Add("Bios", "BIOS & power", 59728);
			Add("System", "System", 59248);
			Add("Background", "Background & updates", 59541);
			Add("Input", "Keyboard & mouse", 59237);
			Add("Controller", "Controller", 59388);
			Add("Macro", "Macros", 59151);
			Add("Tuning", "Overclock & tuning", 60490);
			Section("PRIVACY & APPS");
			Add("Privacy", "Privacy", 59182);
			Add("Debloat", "Debloat", 59165);
			Add("Services", "Services", 59666);
			Add("Startup", "Startup apps", 59368);
			Section("PERSONALIZE");
			Add("Customize", "Customize", 59249);
			Section("TOOLS");
			Add("Clean", "Clean up", 59213);
			Add("Restore", "Restore & undo", 59255);
			Add("Settings", "Settings", 59155);
		}
		else
		{
			Add("Home", "Home & PC Stats", 59407);
			Add("Windows", "Windows Optimization", 59155);
			Add("Ping", "Network Optimization", 59449);
			Add("Debloat", "Debloat Optimization", 59213);
			Add("Tuning", "GPU Optimization", 60490);
			Add("Extra", "Extra Optimization", 59165);
		}
		_devLabel = new TextBlock
		{
			Name = "DevLabel",
			Text = "DEVELOPER",
			Style = navLabel,
			Visibility = Visibility.Collapsed
		};
		Nav.Children.Add(_devLabel);
		_navOwner = new RadioButton
		{
			Name = "NavOwner",
			Content = "Owner panel",
			Tag = '\ue7ef'.ToString(),
			Style = navItem,
			Visibility = Visibility.Collapsed
		};
		_navOwner.Checked += Nav_Checked;
		RegisterName(_navOwner.Name, _navOwner);
		Nav.Children.Add(_navOwner);
		_navLaunch = new RadioButton
		{
			Name = "NavLaunch",
			Content = "Launch updates",
			Tag = '\ue898'.ToString(),
			Style = navItem,
			Visibility = Visibility.Collapsed
		};
		_navLaunch.Checked += Nav_Checked;
		RegisterName(_navLaunch.Name, _navLaunch);
		Nav.Children.Add(_navLaunch);
		_navTest = new RadioButton
		{
			Name = "NavTest",
			Content = "Test features",
			Tag = '\ue9d9'.ToString(),
			Style = navItem,
			Visibility = Visibility.Collapsed
		};
		_navTest.Checked += Nav_Checked;
		RegisterName(_navTest.Name, _navTest);
		Nav.Children.Add(_navTest);
		void Add(string key, string label, int glyph)
		{
			RadioButton radioButton = new RadioButton
			{
				Name = "Nav" + key,
				Content = label,
				Tag = ((char)glyph).ToString(),
				Style = navItem
			};
			radioButton.Checked += Nav_Checked;
			RegisterName(radioButton.Name, radioButton);
			Nav.Children.Add(radioButton);
		}
		void Section(string text)
		{
			Nav.Children.Add(new TextBlock
			{
				Text = text,
				Style = navLabel
			});
		}
	}

	private async Task ShowLayoutPickerAsync()
	{
		string mode = AppConfig.Current.Layout;
		string chosen;
		if (mode == "Advanced" || mode == "Legacy")
		{
			chosen = mode;
		}
		else if (mode == "Once" && SettingsStore.Default.Current.LayoutAsked)
		{
			return;
		}
		else
		{
			chosen = ((await ConfirmAsync("Choose your layout", "Advanced is the new streamlined six-tab layout, recommended for most people. Legacy UI is the classic sidebar with every page listed separately.", "Advanced", "Legacy UI", danger: false)) ? "Advanced" : "Legacy");
			SettingsStore.Default.Update((AppSettings c) =>
			{
				c.LayoutAsked = true;
			});
		}
		if (!string.Equals(chosen, SettingsStore.Default.Current.LayoutMode, StringComparison.Ordinal))
		{
			SettingsStore.Default.Update((AppSettings c) =>
			{
				c.LayoutMode = chosen;
			});
		}
		BuildNav(chosen);
		UpdateAccountUi();
		Navigate("Home");
	}

	private void Nav_Checked(object sender, RoutedEventArgs e)
	{
		if (IsInitialized && sender is RadioButton radioButton && radioButton.Name.StartsWith("Nav", StringComparison.Ordinal))
		{
			string name = radioButton.Name;
			Navigate(name.Substring(3, name.Length - 3));
		}
	}

	private UserControl CreatePage(string key)
	{
		return key switch
		{
			"Gaming" => (UserControl)new TweaksPage("Gaming"), 
			"Ping" => new PingPage(), 
			"Performance" => new TweaksPage("Performance"), 
			"System" => new TweaksPage("System"), 
			"Background" => new TweaksPage("Background"), 
			"Input" => new TweaksPage("Input"), 
			"Controller" => new TweaksPage("Controller"), 
			"Privacy" => new TweaksPage("Privacy"), 
			"Customize" => new TweaksPage("Customize"), 
			"Services" => new TweaksPage("Services"), 
			"Debloat" => new DebloatPage(), 
			"Startup" => new StartupPage(), 
			"Clean" => new CleanPage(), 
			"Restore" => new RestorePage(), 
			"Settings" => new SettingsPage(), 
			"Search" => new SearchPage(), 
			"Profiles" => new ProfilesPage(), 
			"Bios" => new BiosPage(), 
			"Launch" => new LaunchUpdatesPage(), 
			"Macro" => new MacrosPage(), 
			"Tuning" => new TuningPage(), 
			"Windows" => new HubPage("Windows"), 
			"Extra" => new HubPage("Extra"), 
			"Assistant" => new AssistantPage(), 
			"Test" => new TestFeaturesPage(), 
			"Owner" => new OwnerPage(), 
			_ => new HomePage(), 
		};
	}

	public void Navigate(string key)
	{
		if (!_pages.TryGetValue(key, out var value))
		{
			bool flag = !AccountService.CanOpen(key);
			value = (flag ? new LockedPage(key) : CreatePage(key));
			_pages[key] = value;
			if (flag)
			{
				_builtLocked.Add(key);
			}
		}
		if (key != "Search")
		{
			_beforeSearch = key;
			if (GlobalSearch.Text.Length > 0)
			{
				GlobalSearch.Text = "";
			}
		}
		_current = key;
		if (FindName("Nav" + key) is RadioButton { IsChecked: var isChecked } radioButton)
		{
			if (isChecked != true)
			{
				radioButton.IsChecked = true;
			}
		}
		else
		{
			foreach (RadioButton item in Nav.Children.OfType<RadioButton>())
			{
				item.IsChecked = false;
			}
		}
		if (PageHost.Content != value)
		{
			PageHost.Content = value;
			value.Opacity = 0.0;
			Transform transform = (value.RenderTransform = new TranslateTransform(0.0, 10.0));
			TranslateTransform translateTransform = (TranslateTransform)transform;
			CubicEase easingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			value.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220.0))
			{
				EasingFunction = easingFunction
			});
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260.0))
			{
				EasingFunction = easingFunction
			});
		}
	}

	private void GlobalSearch_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!IsInitialized)
		{
			return;
		}
		string text = GlobalSearch.Text;
		if (text.Length == 0)
		{
			if (_current == "Search")
			{
				Navigate(_beforeSearch);
			}
			return;
		}
		if (_current != "Search")
		{
			Navigate("Search");
		}
		if (_pages.GetValueOrDefault("Search") is SearchPage searchPage)
		{
			searchPage.SetQuery(text);
		}
	}

	private void GlobalSearch_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Escape)
		{
			GlobalSearch.Text = "";
			PageHost.Focus();
			e.Handled = true;
		}
	}

	private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if ((Keyboard.Modifiers & ModifierKeys.Control) != 0 && (e.Key == Key.F || e.Key == Key.K) && Overlay.Visibility != Visibility.Visible)
		{
			GlobalSearch.Focus();
			GlobalSearch.SelectAll();
			e.Handled = true;
		}
	}

	private async Task ShowAnnouncementAsync()
	{
		AppConfig config = AppConfig.Current;
		if (Bonus.EventOn(config, DateTime.Now) && AccountService.RealTier.Rank() > AccountService.RoleTier.Rank())
		{
			ShowToast(((config.EventName.Length > 0) ? (config.EventName + ": ") : "") + $"you have {AccountService.RealTier} until {Bonus.Day(config.EventUntil):d MMMM}.", ToastKind.Success);
		}
		string text = config.Announcement;
		bool paid = AccountService.RoleTier.AtLeast(AccountTier.Premium);
		bool forMe = config.AnnouncementFor switch
		{
			"Free" => !paid,
			"Paid" => paid,
			_ => true
		};
		if (text.Length != 0 && forMe && Bonus.StillOn(config.AnnouncementUntil, DateTime.Now) && !(text == SettingsStore.Default.Current.SeenAnnouncement) && Overlay.Visibility != Visibility.Visible)
		{
			bool button = config.AnnouncementButton.Length > 0 && config.AnnouncementUrl.Length > 0;
			if (await ConfirmAsync((config.AnnouncementTitle.Length > 0) ? config.AnnouncementTitle : "Announcement", text, button ? config.AnnouncementButton : "OK", button ? "Close" : "", danger: false) && button)
			{
				Ui.OpenUrl(config.AnnouncementUrl);
			}
			SettingsStore.Default.Update((AppSettings c) =>
			{
				c.SeenAnnouncement = text;
			});
		}
	}

	private async Task OfferToFinishGameModeAsync()
	{
		GameSessionState current = GameSession.Current;
		bool flag = current == null || Overlay.Visibility == Visibility.Visible;
		if (!flag)
		{
			flag = !(await ConfirmAsync("Game Mode is still on", $"Game Mode was started on {current.Started:d MMM 'at' HH:mm} and never ended, so some background services are still paused and your power plan is still on maximum.\n\nEnd it now and put everything back?", "End Game Mode", "Keep it on", danger: false));
		}
		if (flag)
		{
			return;
		}
		try
		{
			int value = await Task.Run((Func<int>)GameSession.End);
			ActivityLog.Default.Add("Ended Game Mode", $"{value} service(s) started again, power plan restored", ok: true);
			ShowToast("Game Mode ended. Everything is back to normal.", ToastKind.Success);
		}
		catch (Exception ex)
		{
			ShowToast("Couldn't end Game Mode: " + TweakItem.Friendly(ex), ToastKind.Error);
		}
	}

	public void ShowToast(string message, ToastKind kind)
	{
		ToastText.Text = message;
		(ToastIcon.Text, ToastIcon.Foreground) = kind switch
		{
			ToastKind.Error => ("\uea39", (Brush)FindResource("DangerBrush")), 
			ToastKind.Success => ("\ue930", (Brush)FindResource("SuccessBrush")), 
			_ => ("\ue946", (Brush)FindResource("AccentBrush")), 
		};
		ToastBox.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160.0)));
		_toastTimer.Stop();
		_toastTimer.Interval = TimeSpan.FromSeconds((kind == ToastKind.Error) ? 6.0 : 3.6);
		_toastTimer.Start();
	}

	private void HideToast()
	{
		_toastTimer.Stop();
		ToastBox.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(300.0)));
	}

	public Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText, bool danger)
	{
		_dialog?.TrySetResult(result: false);
		_dialog = new TaskCompletionSource<bool>();
		DialogTitle.Text = title;
		DialogMessage.Text = message;
		DialogOk.Content = confirmText;
		DialogDanger.Content = confirmText;
		bool flag = !string.IsNullOrEmpty(confirmText);
		DialogOk.Visibility = ((!flag | danger) ? Visibility.Collapsed : Visibility.Visible);
		DialogDanger.Visibility = ((!(flag & danger)) ? Visibility.Collapsed : Visibility.Visible);
		DialogCancel.Content = cancelText;
		DialogCancel.Visibility = (string.IsNullOrEmpty(cancelText) ? Visibility.Collapsed : Visibility.Visible);
		BusyCard.Visibility = Visibility.Collapsed;
		DialogCard.Visibility = Visibility.Visible;
		ShowOverlay();
		return _dialog.Task;
	}

	private void DialogOk_Click(object sender, RoutedEventArgs e)
	{
		CloseDialog(result: true);
	}

	private void DialogCancel_Click(object sender, RoutedEventArgs e)
	{
		CloseDialog(result: false);
	}

	private void CloseDialog(bool result)
	{
		Overlay.Visibility = Visibility.Collapsed;
		TaskCompletionSource<bool>? dialog = _dialog;
		_dialog = null;
		dialog?.TrySetResult(result);
	}

	public void SetBusy(string? message)
	{
		if (message == null)
		{
			Overlay.Visibility = Visibility.Collapsed;
			return;
		}
		BusyText.Text = message;
		DialogCard.Visibility = Visibility.Collapsed;
		BusyCard.Visibility = Visibility.Visible;
		ShowOverlay();
	}

	private void ShowOverlay()
	{
		Overlay.Visibility = Visibility.Visible;
		Overlay.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140.0)));
	}

	private void ApplyWindowFrame()
	{
		nint handle = new WindowInteropHelper(this).Handle;
		int value = 2;
		int value2 = 1;
		Native.DwmSetWindowAttribute(handle, 33, ref value, 4);
		Native.DwmSetWindowAttribute(handle, 20, ref value2, 4);
	}

	private void OnStateChanged()
	{
		RootGrid.Margin = ((WindowState == WindowState.Maximized) ? new Thickness(7.0) : new Thickness(0.0));
		MaxButton.Content = ((WindowState == WindowState.Maximized) ? "\ue923" : "\ue922");
	}

	private void AssistantFab_Click(object sender, RoutedEventArgs e)
	{
		if (_assistantOpen)
		{
			CloseAssistantPop();
		}
		else if (!AccountService.CanOpen("Assistant"))
		{
			Navigate("Assistant");
		}
		else
		{
			OpenAssistantPop();
		}
	}

	private void AssistantPopClose_Click(object sender, RoutedEventArgs e)
	{
		CloseAssistantPop();
	}

	private void AssistantPopKey_Click(object sender, RoutedEventArgs e)
	{
		_popAssistant?.TriggerApiKey();
	}

	private void AssistantPopNew_Click(object sender, RoutedEventArgs e)
	{
		_popAssistant?.TriggerNewChat();
	}

	private void OpenAssistantPop()
	{
		if (_popAssistant == null)
		{
			_popAssistant = new AssistantPage();
			_popAssistant.SetCompact();
			AssistantPopHost.Content = _popAssistant;
		}
		_assistantOpen = true;
		AssistantPop.Visibility = Visibility.Visible;
		AssistantPop.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(150.0)));
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		AssistantPopScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.92, 1.0, TimeSpan.FromMilliseconds(180.0))
		{
			EasingFunction = easingFunction
		});
		AssistantPopScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.92, 1.0, TimeSpan.FromMilliseconds(180.0))
		{
			EasingFunction = easingFunction
		});
		Dispatcher.BeginInvoke((Action)(() =>
		{
			if (_popAssistant?.FindName("Input") is TextBox textBox)
			{
				textBox.Focus();
			}
		}), DispatcherPriority.Loaded);
	}

	private void CloseAssistantPop()
	{
		_assistantOpen = false;
		DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(130.0));
		doubleAnimation.Completed += delegate
		{
			if (!_assistantOpen)
			{
				AssistantPop.Visibility = Visibility.Collapsed;
			}
		};
		AssistantPop.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		AssistantPopScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.96, TimeSpan.FromMilliseconds(130.0)));
		AssistantPopScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 0.96, TimeSpan.FromMilliseconds(130.0)));
	}

	private void Minimize_Click(object sender, RoutedEventArgs e)
	{
		WindowState = WindowState.Minimized;
	}

	private void Maximize_Click(object sender, RoutedEventArgs e)
	{
		WindowState = ((WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void RestartAsAdmin_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			Process.Start(new ProcessStartInfo(Environment.ProcessPath)
			{
				UseShellExecute = true,
				Verb = "runas"
			});
			Application.Current.Shutdown();
		}
		catch (Win32Exception)
		{
			ShowToast("Windows didn't give admin rights, so Artemis Tweaks stays in limited mode.", ToastKind.Error);
		}
	}

	private async void RestartPc_Click(object sender, RoutedEventArgs e)
	{
		await RestartPcAsync();
	}

	public async Task RestartPcAsync()
	{
		if (!(await ConfirmAsync("Restart your PC now?", "Save anything you have open first. Your PC will restart right away.", "Restart now", "Not now", danger: false)))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/r /t 0")
			{
				CreateNoWindow = true,
				UseShellExecute = false
			});
		}
		catch (Exception ex)
		{
			ShowToast("Couldn't restart: " + ex.Message, ToastKind.Error);
		}
	}
}
