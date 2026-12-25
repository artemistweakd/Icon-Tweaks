using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace IconTweaks.Core;

public static class TweakCatalog
{
	private const string Cv = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion";

	private const string Adv = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced";

	private const string Pol = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows";

	private const string Edge = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge";

	private const string Ctl = "HKLM\\SYSTEM\\CurrentControlSet\\Control";

	private const string Svc = "HKLM\\SYSTEM\\CurrentControlSet\\Services";

	private const string Cpu = "54533251-82be-4824-96c1-47b60b740d00";

	private const string Sleep = "238c9fa8-0aad-41ed-83f4-97be242c8f20";

	private const string Pc = "Restart your PC to finish";

	private const string SignOut = "Sign out and back in to finish";

	private const string Shell = "Sign out and back in (or use Restart Explorer on the Customize page) to finish";

	private const TweakRisk Careful = TweakRisk.Moderate;

	private const TweakRisk Expert = TweakRisk.Advanced;

	public const string Gaming = "Gaming";

	public const string Network = "Network";

	public const string Performance = "Performance";

	public const string System = "System";

	public const string Privacy = "Privacy";

	public const string Customize = "Customize";

	public const string Services = "Services";

	public const string Clean = "Clean";

	public const string Bios = "Bios";

	public const string Profiles = "Profiles";

	public const string Background = "Background";

	public const string Input = "Input";

	public const string Controller = "Controller";

	private const string ProcessorPower = "54533251-82be-4824-96c1-47b60b740d00";

	private const string DiskPower = "0012ee47-9041-4b5d-9b77-535fba8b1442";

	private const string Mouse = "HKCU\\Control Panel\\Mouse";

	private const string MmProfile = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile";

	private const string MmGames = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games";

	private const string Desktop = "HKCU\\Control Panel\\Desktop";

	private const string WindowMetrics = "HKCU\\Control Panel\\Desktop\\WindowMetrics";

	private const string ExplorerAdvanced = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced";

	private const string ContentDelivery = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager";

	private const string Personalize = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize";

	private const string GameConfig = "HKCU\\System\\GameConfigStore";

	private const string DataCollectionPolicy = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection";

	private static readonly HashSet<string> OneClickCategories = new HashSet<string> { "Gaming", "Performance", "System", "Network" };

	public static IReadOnlyList<CategoryInfo> Categories { get; } = new CategoryInfo[15]
	{
		new CategoryInfo("Gaming", "Gaming", "Settings that give games more of your CPU and GPU, cut background work while you play, and lower input lag.", "\ue7fc"),
		new CategoryInfo("Network", "Ping reducer", "Lower ping and fewer lag spikes.", "\ue701"),
		new CategoryInfo("Performance", "Performance", "Power and CPU settings that keep your PC running at full speed instead of saving energy.", "\ue945"),
		new CategoryInfo("Background", "Background & updates", "Stop Windows and apps using your PC and internet in the background while you play: update downloads, telemetry jobs, browsers that never close and devices put to sleep.", "\ue895"),
		new CategoryInfo("Input", "Keyboard & mouse", "Zero-delay settings for hovering, previews and keys, fixes for keys that pull you out of games, and a test that shows your mouse's real polling rate. Raw mouse input, the shortest key-repeat delay and the Sticky Keys fix are on the Gaming page.", "\ue765"),
		new CategoryInfo("Controller", "Controller", "Keep controllers, wireless adapters and the USB ports they use at full power so they never stutter or drop out, plus a live test of your controller's report rate and stick drift. The fix for the Xbox button opening Game Bar is on the Gaming page.", "\ue7fc"),
		new CategoryInfo("System", "System", "Make Windows itself lighter and snappier, so less runs alongside your games.", "\ue770"),
		new CategoryInfo("Privacy", "Privacy", "Cut down what Windows collects and sends to Microsoft, and the ads it shows you.", "\ue72e"),
		new CategoryInfo("Customize", "Customize", "Make Windows look and work the way you like. These are personal choices, so one-click optimize never touches them.", "\ue771"),
		new CategoryInfo("Services", "Services", "Optional Windows services you may not need. Turning one off stops it running in the background; undo puts it back exactly as it was.", "\ue912"),
		new CategoryInfo("Clean", "Clean up", "Free up disk space.", "\ue74d"),
		new CategoryInfo("Bios", "BIOS & power", "CPU and hardware power settings for the lowest latency, plus checks for BIOS settings like XMP.", "\ue950"),
		new CategoryInfo("Tuning", "GPU & display", "How Windows shows your games on screen and looks after your graphics driver.", "\uec4a"),
		new CategoryInfo("Debloat", "Debloat", "Turn off the extras Microsoft builds into Windows, Edge, Paint and Notepad.", "\ue74c"),
		new CategoryInfo("Profiles", "Game profiles", "One-click setups for specific games.", "\ue7fc")
	};

	public static IReadOnlyList<Tweak> All { get; } = Build();

	public static IEnumerable<Tweak> OneClick => All.Where((Tweak t) => !t.DevPreview && t.Recommended && t.Risk != TweakRisk.Advanced && OneClickCategories.Contains(t.Category));

	private static RegSetting D(string key, string name, int on, int? off, bool missingMeansOn = false)
	{
		return new RegSetting(key, name, RegistryValueKind.DWord, on, off, missingMeansOn);
	}

	private static RegSetting S(string key, string name, string on, string? off)
	{
		return new RegSetting(key, name, RegistryValueKind.String, on, off);
	}

	private static RegistryTweak R(string page, string id, string title, string text, string glyph, string words, RegSetting[] set, TweakRisk risk = TweakRisk.Safe, string? restart = null, int build = 0, Action? after = null, AccountTier? tier = null)
	{
		return new RegistryTweak
		{
			Category = page,
			Id = id,
			Title = title,
			Description = text,
			Glyph = glyph,
			Keywords = words,
			Settings = set,
			Risk = risk,
			Recommended = false,
			Impact = TweakImpact.Low,
			MinBuild = build,
			AfterChange = after,
			MinTier = tier,
			NeedsRestart = (restart != null),
			RestartNote = (restart ?? ""),
			NeedsAdmin = set.Any((RegSetting s) => s.Key.StartsWith("HKLM") || s.Key.Contains("\\Policies\\"))
		};
	}

	private static PowerSettingTweak P(string page, string id, string title, string text, string glyph, string words, TweakRisk risk, bool desktopOnly, params PowerSetting[] set)
	{
		return new PowerSettingTweak(id, title, text, set)
		{
			Category = page,
			Glyph = glyph,
			Keywords = words,
			Risk = risk,
			Recommended = false,
			Impact = TweakImpact.Low,
			DesktopOnly = desktopOnly
		};
	}

	private static PowerSettingTweak PU(string page, string id, string title, string text, string glyph, string words, TweakRisk risk, bool desktopOnly, params PowerSetting[] set)
	{
		return new PowerSettingTweak(id, title, text, set)
		{
			Category = page,
			Glyph = glyph,
			Keywords = words,
			Risk = risk,
			Recommended = false,
			Impact = TweakImpact.Low,
			DesktopOnly = desktopOnly,
			MinTier = AccountTier.Ultimate
		};
	}

	private static ServiceTweak VU(string id, string title, string text, string glyph, string words, TweakRisk risk, params string[] names)
	{
		return new ServiceTweak(id, title, text, names)
		{
			Glyph = glyph,
			Keywords = words,
			Risk = risk,
			Recommended = false,
			Impact = TweakImpact.Low,
			MinTier = AccountTier.Ultimate
		};
	}

	private static ServiceTweak V(string id, string title, string text, string glyph, string words, TweakRisk risk, params string[] names)
	{
		return new ServiceTweak(id, title, text, names)
		{
			Glyph = glyph,
			Keywords = words,
			Risk = risk,
			Recommended = false,
			Impact = TweakImpact.Low
		};
	}

	private static IEnumerable<Tweak> More()
	{
		return new Tweak[94]
		{
			R("Gaming", "sound-ducking", "Stop Windows lowering game volume during calls", "Windows turns other sounds down when it detects a voice call, so your game can go quiet when someone talks. This keeps every volume where you set it.", "\ue767", "volume ducking communications discord call quiet audio", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Multimedia\\Audio", "UserDuckingPreference", 3, null) }, TweakRisk.Safe, "Sign out and back in to finish"),
			R("Gaming", "taskbar-flashing", "Stop taskbar icons flashing", "Apps that want attention no longer flash on the taskbar, which can pop the taskbar up over a borderless game. You won't see that hint from apps like Discord either.", "\ue7c4", "taskbar flash orange borderless popup", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarFlashing", 0, 1) }, TweakRisk.Safe, null, 22621, Native.RefreshShell),
			R("Gaming", "notification-sounds", "Silence notification sounds", "Notifications still appear, they just stop making a noise over your game.", "\ue7ed", "notification sound mute ding quiet", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings", "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", 0, null) }),
			R("Gaming", "aero-shake", "Stop shaking a window minimizing everything", "Moving a window quickly from side to side can minimize all your other windows. This turns that off.", "\ue921", "aero shake minimize windows title bar", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "DisallowShaking", 1, 0) }, TweakRisk.Safe, null, 0, Native.RefreshShell),
			R("Gaming", "winl-off", "Stop Win + L locking your PC mid-game", "Hitting Win + L by accident no longer throws you to the lock screen. It also removes Lock from the Start menu, so skip it if you lock this PC around other people.", "\ue72e", "win l lock screen windows key accident", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\System", "DisableLockWorkstation", 1, null) }, TweakRisk.Moderate),
			new AdapterOptionTweak("eee-off", "Turn off Energy-Efficient Ethernet", "Ethernet adapters can nap between packets to save a little power, and waking up adds small delays or drop-outs on some routers. This keeps the link awake. Your connection drops for a few seconds while the adapter restarts.", "0", "1", "*EEE", "AdvancedEEE", "EnableGreenEthernet", "GigaLite")
			{
				Glyph = "\ue839",
				Keywords = "eee green ethernet energy efficient gigabit lite realtek intel latency"
			},
			new AdapterOptionTweak("flow-control-off", "Turn off Ethernet flow control", "Lets your router or switch ask your PC to pause sending when it's busy. On a home network those pauses can show up as lag spikes. On a slow or overloaded switch it can cause lost packets instead, so turn it back off if things get worse. Your connection drops for a few seconds.", "0", "3", "*FlowControl")
			{
				Glyph = "\ue769",
				Keywords = "flow control pause frames ethernet lag spikes"
			},
			R("Network", "prefer-ipv4", "Prefer IPv4 over IPv6", "If your provider's IPv6 is slow or badly set up, games can connect the long way round. This makes Windows try IPv4 first and keeps IPv6 available. If your IPv6 works well there's nothing to gain.", "\ue968", "ipv4 ipv6 prefer connection slow", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip6\\Parameters", "DisabledComponents", 32, 0) }, TweakRisk.Moderate, "Restart your PC to finish"),
			R("Network", "llmnr-off", "Turn off local name broadcasts (LLMNR)", "Windows shouts unknown names to every device on your network when a lookup fails. Turning it off means less chatter and is safer on public Wi-Fi. Very old network devices may need their IP address instead of a name.", "\ue704", "llmnr multicast name resolution local network security", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows NT\\DNSClient", "EnableMulticast", 0, null) }),
			R("Network", "smart-dns-off", "Look up names on one network at a time", "With Wi-Fi, Ethernet or a VPN connected together, Windows asks all of them to look up each address. This makes it use your main connection first, which also stops lookups leaking around a VPN.", "\ue774", "smart multi homed name resolution dns leak vpn", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows NT\\DNSClient", "DisableSmartNameResolution", 1, null) }),
			R("Network", "teredo-off", "Turn off Teredo tunneling", "Turns off an old way of sending IPv6 through IPv4. Leave it alone if you use Xbox party chat or Xbox app multiplayer, because those can need it.", "\ue705", "teredo tunnel ipv6 xbox nat", new RegSetting[1] { S("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\TCPIP\\v6Transition", "Teredo_State", "Disabled", null) }, TweakRisk.Moderate, "Restart your PC to finish"),
			P("Performance", "cpu-boost", "Boost the CPU more eagerly", "Asks the CPU to jump to its boost speed faster and hold it longer. Can help in games limited by the CPU. Runs warmer.", "\ue945", "turbo boost mode aggressive cpu clock", TweakRisk.Moderate, false, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "be337238-0d82-4146-a960-4f3749d470c7", 2, 1)),
			P("Performance", "cpu-epp", "Tell the CPU to favor speed over saving power", "Modern CPUs choose their own speed using a hint from Windows. This sets that hint to full performance. Uses more power when your PC is lightly busy.", "\ue9d9", "epp energy performance preference speed shift cppc", TweakRisk.Moderate, false, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "36687f9e-e3a5-4dbf-b1dc-15eb381c6863", 0, 33)),
			R("Performance", "ntfs-8dot3", "Stop making old-style short file names", "Windows can keep a second name like PROGRA~1 for each file, for programs from the 1990s. Skipping that makes folders with thousands of files a little quicker. Existing names stay, but a very old installer could complain.", "\ue8a5", "8.3 short names ntfs file system disk", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsDisable8dot3NameCreation", 1, 2) }, TweakRisk.Moderate, "Restart your PC to finish"),
			new LargeRamRegistryTweak
			{
				Category = "Performance",
				Id = "ntfs-memory",
				Title = "Give the file system more memory",
				Description = "Lets Windows keep more file information in memory, which can help when a lot of files are opened at once. The gain is small. Only offered with 16 GB of RAM or more.",
				Glyph = "\ue964",
				Keywords = "ntfs memory usage cache files",
				Risk = TweakRisk.Advanced,
				Recommended = false,
				Impact = TweakImpact.Low,
				NeedsAdmin = true,
				NeedsRestart = true,
				RestartNote = "Restart your PC to finish",
				Settings = new _003C_003Ez__ReadOnlySingleElementList<RegSetting>(D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsMemoryUsage", 2, 0))
			},
			R("Performance", "service-shutdown", "Shorter wait for services at shutdown", "Windows gives background services 5 seconds to stop when you shut down. This makes it 2, so one stuck service holds you up less.", "\ue7e8", "shutdown faster services wait to kill", new RegSetting[1] { S("HKLM\\SYSTEM\\CurrentControlSet\\Control", "WaitToKillServiceTimeout", "2000", "5000") }),
			R("Performance", "fth-off", "Turn off the crash workaround for apps", "When an app keeps crashing, Windows can quietly run it in a slower, more forgiving mode and leave it there. This turns that off. An app that really is buggy may crash more.", "\ue7ba", "fault tolerant heap fth slow game after crash", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\FTH", "Enabled", 0, 1) }, TweakRisk.Advanced, "Restart your PC to finish"),
			R("Background", "restart-warning", "Always warn me before an update restart", "Turns on Windows Update's restart notice, so you hear about it before your PC restarts. Updates still install as normal.", "\ue777", "windows update restart notify reminder reboot", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings", "RestartNotificationsAllowed2", 1, 0) }),
			R("Background", "chrome-background", "Stop Chrome running after you close it", "Chrome can stay open in the background for its extensions. This makes closing it really close it. Chrome will say it's managed by your organization while it's on.", "\ue774", "google chrome background memory ram browser", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Google\\Chrome", "BackgroundModeEnabled", 0, null) }),
			R("Background", "store-updates", "Stop Store apps updating by themselves", "The Microsoft Store stops downloading app updates on its own. Open the Store and update now and then, because updates fix security problems and Game Pass games need them.", "\ue719", "microsoft store auto update download", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\WindowsStore", "AutoDownload", 2, null) }, TweakRisk.Moderate),
			R("Background", "device-info-downloads", "Stop downloading device icons and info", "Windows fetches pictures and extra details for things you plug in. They work the same without it.", "\ue772", "device metadata download icons printers", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Device Metadata", "PreventDeviceMetadataFromNetwork", 1, 0) }),
			R("Background", "app-archiving", "Stop Windows archiving apps you rarely open", "To save space, Windows can remove most of a Store app you haven't used and download it again when you open it. This keeps your apps fully installed.", "\ue7b8", "archive apps store offload space", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\Appx", "AllowAutomaticAppArchiving", 0, null) }),
			R("Background", "maps-updates", "Stop automatic map downloads", "Stops Windows updating offline maps in the background.", "\ue707", "maps offline auto update", new RegSetting[1] { D("HKLM\\SYSTEM\\Maps", "AutoUpdateEnabled", 0, null) }),
			R("Background", "speech-updates", "Stop speech model downloads", "Stops Windows downloading new speech and voice models in the background. The ones you have keep working.", "\ue720", "speech model update voice download", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Speech", "AllowSpeechModelUpdate", 0, null) }),
			R("Input", "win-shortcuts-off", "Turn off Windows key shortcuts", "Shortcuts like Win + D and Win + E stop working, so catching the Windows key can't throw you out of a game. That includes useful ones like Win + V and Win + Shift + S. The key alone still opens Start.", "\ue765", "windows key shortcuts winkeys disable hotkeys", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer", "NoWinKeys", 1, null) }, TweakRisk.Moderate, "Sign out and back in to finish"),
			R("Input", "text-suggestions-off", "Turn off typing suggestions", "Stops word suggestions popping up while you type on a physical keyboard.", "\ue8d2", "text prediction suggestions keyboard hardware multilingual", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\Input\\Settings", "EnableHwkbTextPrediction", 0, null, missingMeansOn: true),
				D("HKCU\\Software\\Microsoft\\Input\\Settings", "MultilingualEnabled", 0, null, missingMeansOn: true)
			}),
			R("Input", "autocorrect-off", "Turn off Windows autocorrect", "Stops Windows changing or underlining words you type in Store apps and on the touch keyboard. Browsers and Office use their own spell check.", "\ue8ac", "autocorrect spell check typing", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\TabletTip\\1.7", "EnableAutocorrection", 0, 1),
				D("HKCU\\Software\\Microsoft\\TabletTip\\1.7", "EnableSpellchecking", 0, 1)
			}),
			R("Input", "touch-feedback-off", "Hide touch circles", "Removes the circles Windows draws where you tap a touchscreen.", "\ue815", "touch feedback visual circles gesture", new RegSetting[2]
			{
				D("HKCU\\Control Panel\\Cursors", "ContactVisualization", 0, 1),
				D("HKCU\\Control Panel\\Cursors", "GestureVisualization", 0, 31)
			}, TweakRisk.Safe, "Sign out and back in to finish"),
			R("Input", "edge-swipe-off", "Turn off touch swipes from the screen edge", "Swiping in from the side of a touchscreen no longer opens panels over your game.", "\ue7c9", "edge swipe touchscreen gesture tablet", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\EdgeUI", "AllowEdgeSwipe", 0, null) }, TweakRisk.Safe, "Restart your PC to finish"),
			R("Input", "ink-workspace-off", "Turn off the pen menu", "Removes the pen menu from the taskbar. Pens still work for writing and drawing.", "\ue76d", "windows ink workspace pen stylus", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\WindowsInkWorkspace", "AllowWindowsInkWorkspace", 0, null) }, TweakRisk.Safe, "Sign out and back in (or use Restart Explorer on the Customize page) to finish"),
			R("Controller", "usb-suspend-global", "Turn off USB sleep for the whole PC", "Tells Windows' USB driver never to put idle devices to sleep, whatever power plan you use. Helps with controllers, headsets and mice that drop out. Uses more battery on a laptop.", "\ue88e", "usb selective suspend global driver controller disconnect", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Services\\USB", "DisableSelectiveSuspend", 1, null) }, TweakRisk.Moderate, "Restart your PC to finish"),
			new DevicePowerTweak("usb-audio-power", "Stop Windows turning off USB headsets and mics", "Windows can power down a USB headset, DAC or microphone when it's quiet, which causes pops, delays or drop-outs when sound starts again. This keeps the ones plugged in now awake.", "$_.Class -eq 'MEDIA' -and $_.InstanceId -like 'USB\\*'", "No USB headset or microphone with a power setting was found")
			{
				Glyph = "\ue7f6",
				Keywords = "usb headset dac microphone pop crackle power",
				Recommended = false,
				Impact = TweakImpact.Low
			},
			new DevicePowerTweak("usb-host-power", "Stop Windows turning off the main USB controller", "Everything you plug in goes through your PC's USB controller. This stops Windows powering it down when it looks idle.", "$_.Class -eq 'USB' -and $_.InstanceId -like 'PCI\\*'", "No USB controller with a power setting was found")
			{
				Glyph = "\ue950",
				Keywords = "usb host controller xhci power management",
				Recommended = false,
				Impact = TweakImpact.Low
			},
			R("Controller", "bt-absolute-volume", "Separate Bluetooth headset volume", "Windows and some Bluetooth headsets share one volume control, which can make them far too loud or too quiet. This gives each its own. Turn your headset down before you try it.", "\ue767", "bluetooth absolute volume headset loud quiet", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Bluetooth\\Audio\\AVRCP\\CT", "DisableAbsoluteVolume", 1, 0) }, TweakRisk.Moderate, "Restart your PC to finish"),
			new ServiceTweak("bt-handsfree-off", "Keep Bluetooth headsets in stereo", "When a game or Discord uses a Bluetooth headset's mic, sound can drop to phone-call quality. This turns off the hands-free service behind that, so you'll need another mic for chat.", "BTAGService")
			{
				Category = "Controller",
				Glyph = "\ue7f6",
				Keywords = "bluetooth hands free headset muffled sound quality mic",
				Risk = TweakRisk.Moderate,
				Recommended = false,
				Impact = TweakImpact.Low
			},
			R("Controller", "swift-pair-off", "Stop Bluetooth pairing pop-ups", "Windows stops offering to connect Bluetooth devices it notices nearby. You can still pair them in Settings.", "\ue702", "swift pair bluetooth notification popup", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Bluetooth", "QuickPair", 0, null) }),
			R("Controller", "usb-popups-off", "Stop USB problem pop-ups", "Hides the messages about USB errors and slow charging that can appear while you play.", "\ue88e", "usb notification error slow charger popup", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\Shell\\USB", "NotifyOnUsbErrors", 0, 1),
				D("HKCU\\Software\\Microsoft\\Shell\\USB", "NotifyOnWeakCharger", 0, 1)
			}),
			R("System", "autoplay-off", "Turn off AutoPlay", "Nothing opens or asks what to do when you plug in a USB drive or memory card. Safer, and no pop-ups over games.", "\ue88e", "autoplay usb drive popup security", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoplayHandlers", "DisableAutoplay", 1, 0) }),
			R("System", "long-paths", "Allow very long file paths", "Removes the old 260-character limit for apps that support it. Handy for modding and coding, where folders get deep.", "\ue8b7", "long paths 260 characters mods developer", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem", "LongPathsEnabled", 1, 0) }, TweakRisk.Safe, "Restart your PC to finish"),
			R("System", "shadows-off", "Turn off desktop shadows and fades", "Removes the shadows behind desktop icon names and the see-through selection box. Tiny saving; icon names can be harder to read on a bright wallpaper.", "\ue790", "visual effects shadow icon selection", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewShadow", 0, 1),
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewAlphaSelect", 0, 1)
			}, TweakRisk.Safe, "Sign out and back in (or use Restart Explorer on the Customize page) to finish"),
			R("System", "crash-popups-off", "Hide \"stopped working\" pop-ups", "When a program crashes it simply closes, without a Windows message on top of your game.", "\ue7ba", "crash popup error reporting dialog", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\Windows Error Reporting", "DontShowUI", 1, 0) }),
			R("System", "bsod-details", "Show technical details on crash screens", "Adds the error codes to Windows' crash screen, which makes an unstable overclock or bad driver easier to track down.", "\ue946", "bsod blue screen black screen parameters crash code", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\CrashControl", "DisplayParameters", 1, 0) }, TweakRisk.Safe, "Restart your PC to finish"),
			R("System", "remote-assistance-off", "Turn off Remote Assistance", "Stops anyone being invited to view or control this PC through Windows' old Remote Assistance tool. Quick Assist and Discord screen share aren't affected.", "\ue8af", "remote assistance help security", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Remote Assistance", "fAllowToGetHelp", 0, 1) }),
			R("Privacy", "cloud-clipboard-off", "Keep your clipboard on this PC", "What you copy is no longer sent to your other devices. Win + V history on this PC still works.", "\ue8c8", "clipboard cloud sync copy paste", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "AllowCrossDeviceClipboard", 0, null) }),
			R("Privacy", "language-list-off", "Hide your languages from websites", "Websites can no longer read your Windows language list. Some sites may open in English first.", "\ue774", "language list websites tracking fingerprint", new RegSetting[1] { D("HKCU\\Control Panel\\International\\User Profile", "HttpAcceptLanguageOptOut", 1, null) }),
			R("Privacy", "lockscreen-notifications", "Hide notifications on the lock screen", "Messages no longer show while your PC is locked, so nobody can read them.", "\ue72e", "lock screen notifications messages private", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings", "NOC_GLOBAL_SETTING_ALLOW_TOASTS_ABOVE_LOCK", 0, null) }),
			R("Privacy", "cloud-search-off", "Keep Start search out of your cloud accounts", "Start search stops looking through your OneDrive, Outlook and other Microsoft account content.", "\ue753", "cloud content search onedrive outlook microsoft account", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings", "IsMSACloudSearchEnabled", 0, null),
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings", "IsAADCloudSearchEnabled", 0, null)
			}),
			R("Privacy", "search-history-off", "Stop saving your search history", "Windows stops remembering what you search for in Start on this PC.", "\ue81c", "search history device start menu", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings", "IsDeviceSearchHistoryEnabled", 0, null) }),
			R("Privacy", "account-info-off", "Block apps reading your account info", "Store apps can't see your Windows name, picture or account details. Some Microsoft apps may ask you to sign in by hand.", "\ue77b", "account info permission name picture apps", new RegSetting[1] { S("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\userAccountInformation", "Value", "Deny", "Allow") }, TweakRisk.Moderate),
			R("Privacy", "edge-personalization-off", "Stop Edge using your browsing for ads", "Microsoft Edge stops sending your browsing history to personalize ads, news and search. Edge will say it's managed by your organization while it's on.", "\ue774", "edge personalization ads browsing history", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "PersonalizationReportingEnabled", 0, null) }),
			R("Privacy", "shared-experiences-off", "Turn off sharing between devices", "Stops Windows linking this PC with your other devices. Nearby sharing and parts of Phone Link stop working.", "\ue72d", "cdp nearby sharing cross device phone link", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "EnableCdp", 0, null) }, TweakRisk.Moderate, "Restart your PC to finish"),
			R("Customize", "alt-tab-windows", "Alt + Tab shows only windows", "Browser tabs no longer fill up Alt + Tab, so getting back to your game is quicker.", "\ue7c4", "alt tab edge browser tabs switch", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "MultiTaskingAltTabFilter", 3, null) }, TweakRisk.Safe, null, 0, Native.RefreshShell),
			R("Customize", "snap-flyout-off", "Hide snap layouts on the maximize button", "Pointing at a window's maximize button no longer opens the layout picker. Win + Z still does.", "\ue740", "snap layouts maximize hover flyout", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "EnableSnapAssistFlyout", 0, 1) }, TweakRisk.Safe, null, 22000, Native.RefreshShell),
			R("Customize", "snap-bar-off", "Hide the snap bar at the top of the screen", "Dragging a window upward no longer drops down the layout bar. You can still snap to the edges.", "\ue740", "snap bar drag window top", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "EnableSnapBar", 0, 1) }, TweakRisk.Safe, null, 22621, Native.RefreshShell),
			R("Customize", "start-more-pins", "More pinned apps in Start", "Gives your pinned apps more room in the Start menu and Recommended less.", "\ue718", "start menu layout pins recommended", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_Layout", 1, 0) }, TweakRisk.Safe, null, 22621, Native.RefreshShell),
			R("Customize", "compact-view", "Compact File Explorer", "Puts files and folders closer together, so more fit on screen.", "\ue8fd", "explorer compact view spacing", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "UseCompactMode", 1, 0) }, TweakRisk.Safe, null, 22000, Native.RefreshShell),
			R("Customize", "reopen-folders", "Reopen folders after signing in", "Folders you had open come back the next time you sign in.", "\ue8b7", "restore previous folder windows logon", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "PersistBrowsers", 1, 0) }),
			R("Customize", "wallpaper-quality", "Full-quality wallpaper", "Windows squeezes JPG wallpapers a little. This keeps full quality. Set your wallpaper again afterward to see it.", "\ue91b", "wallpaper compression jpeg quality", new RegSetting[1] { D("HKCU\\Control Panel\\Desktop", "JPEGImportQuality", 100, null) }),
			R("Customize", "startup-sound-off", "Turn off the Windows startup sound", "Your PC starts silently.", "\ue74f", "startup sound boot chime", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Authentication\\LogonUI\\BootAnimation", "DisableStartupSound", 1, 0) }),
			V("svc-mediashare", "Turn off media sharing", "Stops Windows Media Player sharing your music and videos with other devices at home.", "\ue8d6", "wmpnetworksvc media player network sharing", TweakRisk.Safe, "WMPNetworkSvc"),
			V("svc-offline-files", "Turn off Offline Files", "Only used to keep copies of files from a work network.", "\ue8b7", "cscservice offline files work", TweakRisk.Safe, "CscService"),
			V("svc-smartcard", "Turn off smart card services", "Only needed if you sign in with a smart card or a USB security key that acts as one.", "\ue8d7", "smart card scardsvr security", TweakRisk.Moderate, "SCardSvr", "ScDeviceEnum", "SCPolicySvc"),
			V("svc-sensors", "Turn off sensor services", "Handles automatic brightness and screen rotation. Desktops rarely have either; leave it on for laptops and tablets.", "\ue957", "sensor brightness rotation", TweakRisk.Moderate, "SensorService", "SensrSvc", "SensorDataService"),
			V("svc-payments", "Turn off payments and NFC", "Used for tap-to-pay hardware, which gaming PCs don't have.", "\ue8c7", "nfc payments semgrsvc", TweakRisk.Safe, "SEMgrSvc"),
			V("svc-remote-desktop", "Turn off Remote Desktop", "Stops other computers connecting to this one with Remote Desktop. Connecting out to other PCs still works.", "\ue8af", "remote desktop rdp termservice security", TweakRisk.Moderate, "UmRdpService", "SessionEnv", "TermService"),
			V("svc-remote-registry", "Turn off Remote Registry", "Lets other computers change this PC's registry. Home PCs have no use for it, and it's normally off already.", "\ue912", "remote registry security", TweakRisk.Safe, "RemoteRegistry"),
			V("svc-compat", "Turn off the compatibility assistant", "Watches programs you run for known problems. Without it, older games won't get automatic compatibility fixes.", "\ue90f", "pcasvc program compatibility assistant", TweakRisk.Moderate, "PcaSvc"),
			V("svc-scanner", "Turn off scanner support", "Stops the service for scanners and some cameras. Leave it on if you scan documents.", "\ue8fe", "stisvc scanner camera wia", TweakRisk.Moderate, "StiSvc"),
			R("Clean", "storage-weekly", "Run Storage Sense every week", "Cleans temporary files once a week instead of waiting for the drive to fill up. Needs \"Automatic clean-up (Storage Sense)\" turned on.", "\ue787", "storage sense weekly schedule", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\StorageSense\\Parameters\\StoragePolicy", "2048", 7, 0) }),
			R("Clean", "recycle-30", "Empty old Recycle Bin items automatically", "Storage Sense permanently deletes anything that's been in the Recycle Bin for more than 30 days. Those files can't be brought back, so check your bin first.", "\ue74d", "recycle bin 30 days automatic delete", new RegSetting[2]
			{
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\StorageSense\\Parameters\\StoragePolicy", "08", 1, 0),
				D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\StorageSense\\Parameters\\StoragePolicy", "256", 30, 30)
			}, TweakRisk.Moderate),
			R("Clean", "small-dumps", "Save small crash files", "A Windows crash can leave a file several GB in size. This saves a tiny one instead, which is still enough for most troubleshooting.", "\ue8a5", "memory dump minidump crash disk space", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\CrashControl", "CrashDumpEnabled", 3, 7) }, TweakRisk.Safe, "Restart your PC to finish"),
			R("Clean", "crash-reports-off", "Stop storing app crash reports", "Windows stops writing and keeping a report each time a program crashes.", "\ue9f9", "windows error reporting wer reports disk", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\Windows Error Reporting", "Disabled", 1, 0) }),
			R("Clean", "update-cache", "Keep a smaller update cache", "Limits the space Windows uses for shared update downloads to 5% of your drive instead of 20%.", "\ue896", "delivery optimization cache size disk", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", "DOMaxCacheSize", 5, null) }),
			P("Bios", "cpu-max", "Allow full CPU speed", "Makes sure your power plan lets the CPU reach 100%. Some laptop makers and old guides set this to 99%, which switches boost off.", "\ue945", "maximum processor state 99 100 turbo boost", TweakRisk.Safe, false, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "bc5038f7-23e0-4960-96da-33abaf5935ec", 100, 100)),
			P("Bios", "prefer-pcores", "Prefer performance cores", "On CPUs with two kinds of core, such as Intel 12th gen and newer, this asks Windows to use the fast ones first. Windows usually does well by itself, so test it in your games. Does nothing on other CPUs.", "\ue950", "p-core e-core hybrid intel scheduling heterogeneous", TweakRisk.Advanced, true, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "93b8b6dc-0698-4d1c-9ee4-0644e900c85d", 2, 5), new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "bae08b81-2d5e-4688-ad6a-13243356654b", 2, 5)),
			P("Bios", "throttle-states", "Turn off CPU throttle states", "Stops Windows using an old way of slowing the CPU down to save power. Your CPU's own heat protection still works.", "\ue9d9", "throttle states t-states processor", TweakRisk.Moderate, true, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "3b04d4fd-1cc7-4f23-ab1c-d1337819c4bb", 0, 2)),
			P("Bios", "wake-timers", "Stop apps waking your PC", "Scheduled tasks and updates can't wake the PC from sleep. Alarms set in Windows won't wake it either.", "\ue708", "wake timers sleep night turns on by itself", TweakRisk.Safe, false, new PowerSetting("238c9fa8-0aad-41ed-83f4-97be242c8f20", "bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d", 0, 1)),
			P("Bios", "hybrid-sleep", "Turn off hybrid sleep", "Sleep stops writing a copy of your memory to the drive each time, so it's quicker. If the power goes out while the PC sleeps, unsaved work is lost.", "\ue708", "hybrid sleep hibernate ssd writes", TweakRisk.Moderate, true, new PowerSetting("238c9fa8-0aad-41ed-83f4-97be242c8f20", "94ac6d29-73ce-41a6-809f-6363ba21b47e", 0, 1)),
			P("Bios", "never-sleep", "Never sleep by itself", "Your PC stays awake until you put it to sleep, so downloads and long matches with a controller aren't cut off. Uses more electricity.", "\ue706", "sleep never idle standby download", TweakRisk.Safe, true, new PowerSetting("238c9fa8-0aad-41ed-83f4-97be242c8f20", "29f6c1db-86da-48c5-9fdb-f2b67b1f44da", 0, 1800)),
			new DxOptionTweak("vrr-games", "Variable refresh rate for more games", "Lets Windows use G-Sync or FreeSync in fullscreen games that don't support it themselves, for less tearing. Needs a monitor and graphics card that support it.", "VRROptimizeEnable")
			{
				Glyph = "\ue7f4",
				MinBuild = 18362,
				Keywords = "vrr gsync freesync tearing refresh rate"
			},
			new DxOptionTweak("auto-hdr", "Auto HDR", "Adds HDR color to games made without it. Needs an HDR monitor with HDR turned on, and \"Optimizations for windowed games\" on the Gaming page.", "AutoHDREnable")
			{
				Glyph = "\ue706",
				MinBuild = 22000,
				Keywords = "hdr color brightness monitor"
			},
			R("Tuning", "mpo-off", "Fix flicker and stutter from screen overlays (MPO)", "Turns off a Windows feature that draws windows in separate layers. Try it only if you see flickering, black flashes or stutter with a video or Discord open. Otherwise leave it, because it can raise input lag in windowed games.", "\ue7f4", "mpo multiplane overlay flicker black screen stutter discord alt tab", new RegSetting[2]
			{
				D("HKLM\\SOFTWARE\\Microsoft\\Windows\\Dwm", "OverlayTestMode", 5, null),
				D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "DisableOverlays", 1, null)
			}, TweakRisk.Advanced, "Restart your PC to finish"),
			R("Tuning", "driver-updates-off", "Stop Windows Update replacing your drivers", "Windows Update stops installing drivers, so it can't swap your graphics driver for an older one. You'll need to update drivers yourself, including for new hardware.", "\ue895", "windows update driver gpu nvidia amd replace", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1, null) }, TweakRisk.Moderate),
			R("Tuning", "tdr-delay", "Give the graphics driver longer to recover", "Windows restarts the graphics driver if it doesn't answer for 2 seconds, which crashes the game. This waits 10. Helps with heavy games or rendering, but a real freeze lasts longer. It won't fix an unstable overclock.", "\ue916", "tdr delay display driver stopped responding crash timeout", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "TdrDelay", 10, null) }, TweakRisk.Advanced, "Restart your PC to finish"),
			P("Tuning", "adaptive-brightness", "Turn off automatic brightness", "Stops the screen dimming and brightening by itself based on the light in the room. Mostly for laptops.", "\ue706", "adaptive brightness dimming screen", TweakRisk.Safe, false, new PowerSetting("7516b95f-f776-4464-8c53-06167f40cc99", "fbd9aa66-9553-4097-ba44-ed6e9d65eab8", 0, 1)),
			new ServiceTweak("amd-experience-off", "Turn off AMD's usage reporting", "Stops the AMD User Experience Program service, which sends usage data to AMD. Your driver and AMD Software keep working.", "AUEPLauncher")
			{
				Category = "Tuning",
				Glyph = "\ue9d9",
				Keywords = "amd user experience program telemetry auep radeon",
				Recommended = false,
				Impact = TweakImpact.Low
			},
			R("Debloat", "edge-sidebar", "Remove the Edge sidebar", "Takes Copilot and the app sidebar out of Microsoft Edge.", "\ue90c", "edge sidebar copilot hubs", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "HubsSidebarEnabled", 0, null) }),
			R("Debloat", "edge-shopping", "Turn off Edge shopping and rewards", "Stops Edge offering coupons and price comparisons, and hides Microsoft Rewards.", "\ue719", "edge shopping coupons rewards", new RegSetting[2]
			{
				D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "EdgeShoppingAssistantEnabled", 0, null),
				D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "ShowMicrosoftRewards", 0, null)
			}),
			R("Debloat", "edge-news", "Clean new tab page in Edge", "Removes the news feed from Edge's new tab page.", "\ue8a1", "edge new tab news feed msn", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "NewTabPageContentEnabled", 0, null) }),
			R("Debloat", "edge-first-run", "Skip Edge's welcome screens", "Edge opens straight to a page instead of its setup tour.", "\ue8a7", "edge first run welcome setup", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "HideFirstRunExperience", 1, null) }),
			R("Debloat", "onedrive-off", "Turn off OneDrive", "Stops OneDrive syncing and hides it. Don't use this if your Desktop, Documents or Pictures are backed up to OneDrive, or files that are only online won't open until you turn it back on.", "\ue753", "onedrive sync cloud backup disable", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\OneDrive", "DisableFileSyncNGSC", 1, null) }, TweakRisk.Moderate, "Restart your PC to finish"),
			R("Debloat", "click-to-do-off", "Turn off Click to Do", "Removes the AI actions that Copilot+ PCs offer for text and images on your screen.", "\ue8b0", "click to do ai copilot+ windowsai", new RegSetting[1] { D("HKCU\\Software\\Policies\\Microsoft\\Windows\\WindowsAI", "DisableClickToDo", 1, null) }, TweakRisk.Safe, "Restart your PC to finish", 26100),
			R("Debloat", "paint-ai-off", "Remove AI tools from Paint", "Hides Cocreator, Image Creator and generative fill. The normal drawing tools stay.", "\ue790", "paint ai cocreator image creator generative fill", new RegSetting[3]
			{
				D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Paint", "DisableCocreator", 1, null),
				D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Paint", "DisableImageCreator", 1, null),
				D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Paint", "DisableGenerativeFill", 1, null)
			}, TweakRisk.Safe, null, 22621),
			R("Debloat", "notepad-ai-off", "Remove AI tools from Notepad", "Hides Rewrite, Summarize and Write. Notepad goes back to being just Notepad.", "\ue70b", "notepad ai rewrite summarize copilot", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\WindowsNotepad", "DisableAIFeatures", 1, null) }, TweakRisk.Safe, null, 22621)
		};
	}

	private static IEnumerable<Tweak> InputExtra()
	{
		return new Tweak[9]
		{
			R("Input", "key-repeat-rate", "Fastest key-repeat rate", "Sets the speed a held key repeats at to the fastest Windows allows, so menus, chat and movement keys react quicker. Pairs with the shorter key-repeat delay. Turn it back down if keys feel runaway.", "\ue765", "keyboard repeat rate speed fast held key input delay", new RegSetting[1] { S("HKCU\\Control Panel\\Keyboard", "KeyboardSpeed", "31", "20") }, TweakRisk.Safe, null, 0, () =>
			{
				Native.SystemParametersInfo(11u, (uint)ReadInt("HKCU\\Control Panel\\Keyboard", "KeyboardSpeed", 31), IntPtr.Zero, 2u);
			}),
			R("Input", "cursor-blink-off", "Stop the text cursor blinking", "Makes the typing caret stay solid instead of blinking. Removes a small, constant redraw and the flicker it causes. Takes effect after you sign out and back in.", "\ue765", "caret cursor blink rate text input redraw flicker", new RegSetting[1] { S("HKCU\\Control Panel\\Desktop", "CursorBlinkRate", "-1", "530") }, TweakRisk.Safe, "Sign out and back in to finish"),
			R("Input", "mouse-keys-off", "Stop Mouse Keys turning on by accident", "Stops the shortcut (left Alt + left Shift + Num Lock) that switches on controlling the pointer with the numpad, which can hijack your keys mid-game. Takes effect after you sign out and back in.", "\ue962", "mouse keys numpad pointer accessibility shortcut accident", new RegSetting[1] { S("HKCU\\Control Panel\\Accessibility\\MouseKeys", "Flags", "58", "62") }, TweakRisk.Safe, "Sign out and back in to finish"),
			R("Input", "mouse-snap-off", "Stop the pointer jumping to dialog buttons", "Turns off \"Snap To\", which yanks your pointer onto the default button when a dialog opens. Keeps your aim where you left it. Takes effect right away.", "\ue962", "snap to default button pointer jump dialog mouse move", new RegSetting[1] { S("HKCU\\Control Panel\\Mouse", "SnapToDefaultButton", "0", "1") }, TweakRisk.Safe, null, 0, () =>
			{
				Native.SystemParametersInfo(95u, (uint)ReadInt("HKCU\\Control Panel\\Mouse", "SnapToDefaultButton", 0), IntPtr.Zero, 2u);
			}),
			R("Input", "clicklock-off", "Turn off Click Lock", "Stops Windows treating a short hold of the mouse button as a locked click, so there's no brief wait before a normal click registers. Takes effect after you sign out and back in.", "\ue962", "click lock hold drag delay mouse button", new RegSetting[1] { D("HKCU\\Control Panel\\Mouse", "ClickLock", 0, 1) }, TweakRisk.Safe, "Sign out and back in to finish"),
			R("Input", "touchpad-delay-off", "Turn off the touchpad delay", "Laptops with a precision touchpad ignore it for a moment after you type, so a palm can't move the pointer. With this off, the touchpad responds straight away, which helps if you use it while gaming. Your palm can move the pointer while you type.", "\uefa5", "touchpad delay palm rejection laptop precision typing", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\PrecisionTouchPad", "AAPThreshold", 0, 2) }),
			R("Input", "pointer-trails-off", "Turn off mouse pointer trails", "Stops Windows drawing a trail of faded copies behind the pointer, which adds needless redraw and can make the cursor feel smeary. Takes effect right away.", "\ue962", "mouse pointer trails smear redraw cursor lag", new RegSetting[1] { S("HKCU\\Control Panel\\Mouse", "MouseTrails", "0", "6") }, TweakRisk.Safe, null, 0, () =>
			{
				Native.SystemParametersInfo(93u, (uint)ReadInt("HKCU\\Control Panel\\Mouse", "MouseTrails", 0), IntPtr.Zero, 2u);
			}),
			R("Performance", "distribute-timers", "Spread timers across all CPU cores", "Lets Windows share its timer interrupts across every core instead of piling them on the first one. On a multi-core CPU this can smooth frame pacing and trim tiny stalls. Takes effect after a restart.", "\ue916", "distribute timers interrupt multi core latency frame pacing stutter", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel", "DistributeTimers", 1, 0) }, TweakRisk.Safe, "Restart your PC to finish"),
			new AdapterOptionTweak("int-moderation-off", "Turn off network interrupt moderation", "Your network card normally batches incoming packets and reports them a few at a time to save CPU. Turning moderation off makes it hand each one over right away, shaving a little network delay for a bit more CPU use. Your connection drops for a few seconds while the adapter restarts.", "0", "1", "*InterruptModeration", "InterruptModeration")
			{
				Glyph = "\ue839",
				Keywords = "interrupt moderation itr network latency ping delay nic realtek intel"
			}
		};
	}

	private static IEnumerable<Tweak> Ultimate()
	{
		return new Tweak[48]
		{
			R("Gaming", "u-foreground-lock", "Let games grab focus instantly", "Removes the short delay Windows enforces before a program can jump to the front, so a game or its launcher takes focus the moment it opens.", "\ue7c4", "foreground lock timeout focus steal alt tab", new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Desktop", "ForegroundLockTimeout", RegistryValueKind.DWord, 0, 200000)
			}, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("System", "u-explorer-separate", "Run File Explorer in its own process", "Keeps Explorer windows separate from the desktop and taskbar, so one crashed window can't take the whole taskbar down with it. Uses a little more memory.", "\ue8b7", "explorer separate process taskbar crash stability", new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "SeparateProcess", RegistryValueKind.DWord, 1, 0)
			}, TweakRisk.Moderate, null, 0, Native.RefreshShell, AccountTier.Ultimate),
			R("System", "u-no-disk-warning", "Stop low disk space pop-ups", "Hides the \"Low Disk Space\" warnings Windows shows when a drive gets full. Keep an eye on your free space yourself.", "\ue896", "low disk space warning notification balloon", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer", "NoLowDiskSpaceChecks", 1, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("System", "u-verbose-status", "Show detailed start-up and shutdown messages", "Windows shows exactly what it's doing while it starts up and shuts down, instead of just \"Please wait\". Handy for spotting what's slowing a boot.", "\ue946", "verbose status startup shutdown messages boot", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System", "VerboseStatus", 1, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Customize", "u-auto-end-tasks", "Close frozen apps automatically at shutdown", "Stops the \"This app is preventing shutdown\" screen by closing stuck apps for you. Save your work first, because it won't wait for unsaved changes.", "\ue7e8", "auto end tasks shutdown hung apps wait", new RegSetting[1] { S("HKCU\\Control Panel\\Desktop", "AutoEndTasks", "1", "0") }, TweakRisk.Moderate, null, 0, null, AccountTier.Ultimate),
			R("Input", "u-low-level-hooks", "Drop laggy input hooks faster", "Shortens how long Windows waits on a program that's slow to pass along keyboard and mouse input, so one misbehaving app stutters your input less. Advanced.", "\ue962", "low level hooks timeout input lag stutter", new RegSetting[1] { D("HKCU\\Control Panel\\Desktop", "LowLevelHooksTimeout", 1000, null) }, TweakRisk.Advanced, null, 0, null, AccountTier.Ultimate),
			VU("u-svc-diagpolicy", "Turn off the Diagnostic Policy Service", "Powers the Windows troubleshooters and some automatic problem detection. With it off, the troubleshooters stop working but the background checks stop too.", "\ue9d9", "dps diagnostic policy wdi troubleshooter", TweakRisk.Moderate, "DPS", "WdiServiceHost", "WdiSystemHost"),
			VU("u-svc-biometric", "Turn off Windows biometrics", "Runs fingerprint and face sign-in (Windows Hello biometrics). Turn it off only if you sign in with a PIN or password.", "\ue8d7", "biometric fingerprint face windows hello wbiosrvc", TweakRisk.Moderate, "WbioSrvc"),
			VU("u-svc-touch-keyboard", "Turn off the touch keyboard and handwriting", "Runs the on-screen touch keyboard and pen handwriting. Desktops with a normal keyboard don't need it.", "\ue765", "tablet input touch keyboard handwriting pen", TweakRisk.Moderate, "TabletInputService"),
			VU("u-svc-telephony", "Turn off phone and telephony services", "Left over from PCs that place calls or have a cellular modem. A desktop gaming PC has no use for it.", "\ue717", "telephony phone tapi cellular modem", TweakRisk.Safe, "PhoneSvc", "TapiSrv"),
			VU("u-svc-print-notify", "Turn off printer notifications", "Shows printer pop-ups and manages some printer extras. Printing still works; you just stop the notifications.", "\ue749", "print notify printer notifications spooler", TweakRisk.Moderate, "PrintNotify"),
			VU("u-svc-data-usage", "Turn off data usage tracking", "Tracks how much network data you use, for metered-connection limits. Off, the data usage figures in Settings stop updating.", "\ue774", "data usage dusmsvc metered network", TweakRisk.Safe, "DusmSvc"),
			VU("u-svc-device-setup", "Turn off automatic device setup", "Fetches drivers and info when you plug something in. With it off, new devices may need you to install drivers yourself.", "\ue772", "device setup manager dsmsvc drivers", TweakRisk.Moderate, "DsmSvc"),
			VU("u-svc-diag-exec", "Turn off the Diagnostic Execution service", "Runs scheduled Windows diagnostics in the background. Safe to turn off on a home PC.", "\ue9d9", "diagnostic execution diagsvc background", TweakRisk.Safe, "diagsvc"),
			VU("u-svc-problem-reports", "Turn off Problem Reports support", "Backs the \"Problem Reports\" control panel that lists past crashes. Turning it off doesn't affect anything you use day to day.", "\ue9f9", "problem reports wercplsupport crash control panel", TweakRisk.Safe, "wercplsupport"),
			VU("u-svc-push-install", "Turn off background app installs", "Lets the Store finish installing apps you picked on another device. Off, it just won't auto-install those in the background.", "\ue7b8", "push to install store background apps", TweakRisk.Safe, "PushToInstallService"),
			VU("u-svc-connected-devices", "Turn off the Connected Devices Platform", "Links this PC with your other devices for things like Nearby Sharing and parts of Phone Link. Turn it off if you don't use those.", "\ue72d", "cdp connected devices nearby sharing phone link", TweakRisk.Moderate, "CDPSvc"),
			VU("u-svc-wallet", "Turn off the Wallet service", "Backs the Microsoft Wallet, which gaming PCs don't use.", "\ue8c7", "wallet payment service", TweakRisk.Safe, "WalletService"),
			VU("u-svc-netbios", "Turn off NetBIOS name helper", "An old local-network name lookup (LMHOSTS). Modern networks don't need it, and turning it off is a small security win.", "\ue704", "lmhosts netbios tcpip name helper", TweakRisk.Safe, "lmhosts"),
			VU("u-svc-ip-helper", "Turn off IP Helper", "Runs IPv6-over-IPv4 tunnels like Teredo and 6to4. Turn it off only if you don't use those or a VPN that needs them.", "\ue968", "ip helper iphlpsvc ipv6 teredo tunnel", TweakRisk.Moderate, "iphlpsvc"),
			VU("u-svc-conn-sharing", "Turn off Internet Connection Sharing", "Lets this PC share its internet with other devices. Off unless you actually use it as a hotspot.", "\ue704", "internet connection sharing ics sharedaccess hotspot", TweakRisk.Safe, "SharedAccess"),
			VU("u-svc-push-notify", "Turn off Windows push notifications", "Delivers toast notifications from apps and the system. Turning it off stops most pop-up notifications, so skip it if you rely on those.", "\ue7e7", "wpn push notifications toast platform", TweakRisk.Moderate, "WpnService"),
			PU("Bios", "u-cpu-latency-boost", "Full CPU speed for input and sound", "When Windows sees work that can't wait, such as input, audio and game threads, it asks the CPU for full speed and wakes every core. Uses a bit more power.", "\ue945", "latency sensitivity hint cpu speed unpark input audio", TweakRisk.Moderate, false, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "619b7505-003b-4e82-b7a6-4dd29c300971", 100, 99), new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "616cdaa5-695e-4545-97ad-97dc2d1bdd88", 100, 50)),
			PU("Bios", "u-fast-cores-awake", "Keep your fast cores awake", "On CPUs with two kinds of core, such as Intel 12th gen and newer, Windows has a separate parking and speed setting for the fast ones. This keeps them all awake at full speed. Runs warmer. Other CPUs don't have a second kind of core, so nothing changes there.", "\ue950", "p-core performance cores hybrid parking class 1 minimum speed", TweakRisk.Moderate, true, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "0cc5b647-c1df-4637-891a-dec35c318584", 100, 10), new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "893dee8e-2bef-41e0-89c6-b55d0929964d", 100, 5)),
			PU("Bios", "u-cpu-ramp", "Speed the CPU up at lower load", "Windows raises the CPU speed once it's about 10% busy instead of waiting longer. Newer CPUs mostly manage their own speed, so this helps older ones more.", "\ue9d9", "performance increase threshold ramp clock speed", TweakRisk.Moderate, false, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "06cadf0e-64ed-448a-8927-ce7bf90eb35d", 10, 30)),
			PU("Bios", "u-cpu-light-idle", "Keep the CPU in light sleep between tasks", "Stops cores dropping into their deepest sleep when they're idle for a moment, so they wake up quicker. Uses more power and runs warmer, and a hotter CPU can boost less, so test it in your games.", "\ue708", "idle promote demote threshold c-states latency wake", TweakRisk.Advanced, true, new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "4b92d758-5a24-4851-a470-815d78aee119", 100, 40), new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "7b224883-b3cc-4d79-819f-8374152cbe7c", 100, 60)),
			R("Network", "u-dns-retry", "Retry failed website lookups straight away", "When a server's address can't be found, Windows remembers the failure for a while and keeps failing. This makes it ask again each time, so reconnecting after a drop works sooner. It doesn't change your ping.", "\ue774", "dns negative cache retry reconnect", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Services\\Dnscache\\Parameters", "MaxNegativeCacheTtl", 0, null) }, TweakRisk.Safe, Pc, 0, null, AccountTier.Ultimate),
			R("Network", "u-mdns-off", "Turn off device discovery broadcasts (mDNS)", "Stops Windows sending and answering \"who's there\" messages on your home network. Skip it if you cast to a TV or use a wireless printer, because they're found this way.", "\ue704", "mdns multicast dns discovery broadcast cast printer", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Services\\Dnscache\\Parameters", "EnableMDNS", 0, null) }, TweakRisk.Moderate, Pc, 0, null, AccountTier.Ultimate),
			R("Network", "u-wpad-off", "Stop searching for a proxy automatically", "Windows looks for a proxy server on your network, which homes almost never have. Turning it off skips that search and closes a known security hole. Leave it on for work or school networks that use one.", "\ue968", "wpad proxy auto detect winhttp security", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Internet Settings\\WinHttp", "DisableWpad", 1, null) }, TweakRisk.Moderate, Pc, 0, null, AccountTier.Ultimate),
			R("Network", "u-tcp-close", "Free up closed connections sooner", "Windows holds a closed connection's port for up to two minutes. This cuts it to 30 seconds, which helps if you run servers, torrents or lots of connections. It doesn't change your ping.", "\ue895", "tcp timed wait delay ports connections", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", "TcpTimedWaitDelay", 30, null) }, TweakRisk.Safe, Pc, 0, null, AccountTier.Ultimate),
			R("System", "u-shortcut-search-off", "Don't hunt for broken shortcuts", "When a shortcut's file is gone, Windows searches your drives for it, which can freeze File Explorer for a while. With this on, it just tells you the file is missing.", "\ue71b", "broken shortcut search resolve link explorer freeze", new RegSetting[2] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer", "NoResolveSearch", 1, null), D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer", "NoResolveTrack", 1, null) }, TweakRisk.Safe, SignOut, 0, null, AccountTier.Ultimate),
			R("System", "u-open-with-web-off", "Skip \"look for an app in the Store\"", "When you open a file Windows doesn't know, it goes straight to your own list of apps instead of offering to search the Store.", "\ue7b8", "open with store unknown file type", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer", "NoInternetOpenWith", 1, null) }, TweakRisk.Safe, SignOut, 0, null, AccountTier.Ultimate),
			R("System", "u-network-thumbs-off", "Don't save thumbnail files on network folders", "Stops hidden thumbs.db files being written to shared folders and NAS drives. Those files can also stop you deleting a folder.", "\ue8b9", "thumbs.db thumbnails network nas folder", new RegSetting[1] { D("HKCU\\Software\\Policies\\Microsoft\\Windows\\Explorer", "DisableThumbsDBOnNetworkFolders", 1, null) }, TweakRisk.Safe, SignOut, 0, null, AccountTier.Ultimate),
			R("System", "u-crash-stay", "Stay on the crash screen", "After a blue screen, the PC waits for you to restart it instead of restarting by itself, so you can read the error. Handy when you test an overclock.", "\ue7ba", "bsod blue screen auto reboot overclock error", new RegSetting[1] { D("HKLM\\SYSTEM\\CurrentControlSet\\Control\\CrashControl", "AutoReboot", 0, 1) }, TweakRisk.Moderate, Pc, 0, null, AccountTier.Ultimate),
			R("System", "u-fast-user-switch-off", "Turn off \"Switch user\"", "Hides \"Switch user\", so a second account can't stay signed in and use memory while you play. Sign out to change accounts.", "\ue748", "fast user switching second account memory", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System", "HideFastUserSwitching", 1, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Background", "u-restart-apps-off", "Don't reopen apps after a restart", "Stops Windows bringing back the apps you had open when you sign in again, so you start with nothing extra running.", "\ue7e8", "restartapps reopen apps sign in startup", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon", "RestartApps", 0, 0, missingMeansOn: true) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Background", "u-auto-signin-off", "Don't sign in by itself after updates", "After an update restart, Windows signs you in behind the lock screen and starts your apps. This makes it wait for you.", "\ue72e", "arso automatic restart sign on update lock screen", new RegSetting[1] { D("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System", "DisableAutomaticRestartSignOn", 1, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Customize", "u-copy-details", "Always show copy speed details", "File copies open with the full speed graph, instead of the small window.", "\ue8c8", "copy move file transfer speed graph more details", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\OperationStatusManager", "EnthusiastMode", 1, 0) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Customize", "u-hide-gallery", "Remove Gallery from File Explorer", "Takes the Gallery link out of File Explorer's side panel. Your photos aren't touched.", "\ue8b9", "explorer gallery sidebar navigation pane remove", new RegSetting[1] { D("HKCU\\Software\\Classes\\CLSID\\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", 0, null) }, TweakRisk.Safe, null, 22631, Native.RefreshShell, AccountTier.Ultimate),
			R("Customize", "u-hide-explorer-home", "Remove Home from File Explorer", "Takes the Home link out of File Explorer's side panel. Works best with File Explorer set to open to This PC.", "\ue80f", "explorer home quick access sidebar remove", new RegSetting[1] { D("HKCU\\Software\\Classes\\CLSID\\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "System.IsPinnedToNameSpaceTree", 0, null) }, TweakRisk.Safe, null, 22621, Native.RefreshShell, AccountTier.Ultimate),
			R("Customize", "u-signin-blur-off", "Remove the blur on the sign-in screen", "Shows your sign-in picture sharp instead of blurred.", "\ue7b5", "acrylic blur logon login screen background", new RegSetting[1] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "DisableAcrylicBackgroundOnLogon", 1, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Customize", "u-last-window", "Taskbar click opens the last window", "When an app has several windows open, clicking its taskbar icon jumps to the one you used last instead of showing previews.", "\ue8a7", "taskbar last active click group windows previews", new RegSetting[1] { D("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "LastActiveClick", 1, null) }, TweakRisk.Safe, Shell, 0, null, AccountTier.Ultimate),
			R("Privacy", "u-nvidia-usage-off", "Opt out of NVIDIA usage data", "Sets the NVIDIA Control Panel's usage data choice to off. Only does something on PCs with an NVIDIA graphics card, and it doesn't change performance.", "\ue7f4", "nvidia telemetry usage data driver control panel", new RegSetting[1] { D("HKLM\\SOFTWARE\\NVIDIA Corporation\\NvControlPanel2\\Client", "OptInOrOutPreference", 0, null) }, TweakRisk.Safe, null, 0, null, AccountTier.Ultimate),
			R("Privacy", "u-settings-sync-off", "Stop syncing your settings to the cloud", "Keeps your theme, passwords and other Windows settings on this PC instead of copying them through your Microsoft account.", "\ue753", "settings sync microsoft account cloud backup theme", new RegSetting[2] { D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\SettingSync", "DisableSettingSync", 2, null), D("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\SettingSync", "DisableSettingSyncUserOverride", 1, null) }, TweakRisk.Moderate, null, 0, null, AccountTier.Ultimate),
			VU("u-svc-webclient", "Turn off web folders (WebDAV)", "Lets File Explorer open folders on old-style web servers. Almost nobody uses it, and turning it off is a small security win.", "\ue774", "webclient webdav web folders", TweakRisk.Safe, "WebClient"),
			VU("u-svc-mixed-reality", "Turn off Windows Mixed Reality services", "Runs Microsoft's own Mixed Reality headsets. Leave it on if you have one of those.", "\ue7f4", "mixed reality vr headset spectrum perception", TweakRisk.Moderate, "spectrum", "SharedRealitySvc", "perceptionsimulation", "MixedRealityOpenXRSvc"),
			VU("u-svc-wireless-display", "Turn off wireless display services", "Lets you send your screen to a TV or display over Wi-Fi (Miracast). Leave it on if you do that.", "\ue7f4", "miracast wireless display cast wfds wifi direct", TweakRisk.Moderate, "WFDSConMgrSvc"),
			VU("u-svc-mobile-data", "Turn off mobile data (SIM) services", "Runs 4G and 5G modems and eSIMs in laptops. A PC without a SIM card doesn't need it.", "\uec3b", "wwan sim cellular 4g 5g esim modem mobile data", TweakRisk.Safe, "WwanSvc", "wlpasvc", "autotimesvc")
		};
	}

	public static string CategoryTitle(string key)
	{
		return Categories.FirstOrDefault((CategoryInfo c) => c.Key == key)?.Title ?? key;
	}

	public static IEnumerable<Tweak> InCategory(string category)
	{
		return All.Where((Tweak t) => t.Category == category);
	}

	private static List<Tweak> Build()
	{
		List<Tweak> list = new List<Tweak>();
		list.Add(new PowerPlanTweak
		{
			Impact = TweakImpact.High,
			Keywords = "power plan cpu speed core parking fps stutter"
		});
		list.Add(new RegistryTweak
		{
			Id = "game-mode",
			Title = "Game Mode",
			Description = "Tells Windows to put the game first: it holds back Windows Update installs and driver installs while you play and gives the game more CPU time.",
			Glyph = "\ue7fc",
			Keywords = "fps priority",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\GameBar", "AutoGameModeEnabled", RegistryValueKind.DWord, 1, 0, MissingMeansOn: true)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "game-dvr",
			Title = "Turn off Xbox background recording",
			Description = "Stops Xbox Game Bar from capturing gameplay in the background, which eats GPU power and FPS. Recording with NVIDIA, AMD or OBS still works.",
			Glyph = "\ue714",
			Impact = TweakImpact.High,
			Keywords = "game dvr capture recording xbox fps",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\System\\GameConfigStore", "GameDVR_Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "HistoricalCaptureEnabled", RegistryValueKind.DWord, 0, null, MissingMeansOn: true)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "gpu-scheduling",
			Title = "Hardware-accelerated GPU scheduling",
			Description = "Lets your graphics card schedule its own work instead of Windows doing it on the CPU. Can lower input lag and is required for DLSS Frame Generation. Needs a GTX 1000 / RX 5000 series card or newer; a few older games stutter with it, so turn it off if one does.",
			Glyph = "\ue7f4",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Risk = TweakRisk.Moderate,
			Keywords = "hags gpu latency dlss frame generation",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", RegistryValueKind.DWord, 2, 1)
			}
		});
		list.Add(new WindowedGamesTweak
		{
			Keywords = "borderless flip model latency auto hdr vrr"
		});
		list.Add(new RegistryTweak
		{
			Id = "fso-off",
			Title = "Turn off fullscreen optimizations",
			Description = "Makes games that use exclusive fullscreen really take over the screen, instead of Windows' optimized borderless mode. Can lower input lag in some older DirectX 9–11 games; in others it makes alt-tab slower or breaks HDR. Try it, and turn it off again if a game feels worse.",
			Glyph = "\ue740",
			Risk = TweakRisk.Advanced,
			Recommended = false,
			Keywords = "fse exclusive fullscreen input lag dx9 dx11",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\System\\GameConfigStore", "GameDVR_FSEBehaviorMode", RegistryValueKind.DWord, 2, 0),
				new RegSetting("HKCU\\System\\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", RegistryValueKind.DWord, 1, 0),
				new RegSetting("HKCU\\System\\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", RegistryValueKind.DWord, 1, 0)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "gamebar-button",
			Title = "Stop the Xbox button opening Game Bar",
			Description = "Pressing the Xbox button on a controller no longer pops Game Bar open in the middle of a match. Game Bar still opens with Win + G.",
			Glyph = "\ue7fc",
			Impact = TweakImpact.Low,
			Keywords = "controller overlay guide button",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\GameBar", "UseNexusForGameBarEnabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new AccessibilityShortcutsTweak
		{
			Impact = TweakImpact.Low,
			Keywords = "shift five times filter keys toggle keys popup"
		});
		list.Add(new RegistryTweak
		{
			Id = "keyboard-delay",
			Title = "Shorter key-repeat delay",
			Description = "Held keys start repeating sooner, using the shortest delay Windows allows. Handy for menus, chat and games that use key repeat. Change it back if you find yourself typing double letters.",
			Glyph = "\ue765",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "keyboard repeat input",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Keyboard", "KeyboardDelay", RegistryValueKind.String, "0", "1")
			},
			AfterChange = () =>
			{
				Native.SystemParametersInfo(23u, (uint)ReadInt("HKCU\\Control Panel\\Keyboard", "KeyboardDelay", 1), IntPtr.Zero, 2u);
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "raw-mouse",
			Title = "Raw mouse input",
			Description = "Turns off \"Enhance pointer precision\" (mouse acceleration) so the same hand movement always turns your aim the same amount. Most players prefer this for shooters.",
			Glyph = "\ue962",
			Recommended = false,
			Keywords = "mouse acceleration aim precision",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\Control Panel\\Mouse", "MouseSpeed", RegistryValueKind.String, "0", "1"),
				new RegSetting("HKCU\\Control Panel\\Mouse", "MouseThreshold1", RegistryValueKind.String, "0", "6"),
				new RegSetting("HKCU\\Control Panel\\Mouse", "MouseThreshold2", RegistryValueKind.String, "0", "10")
			},
			AfterChange = ApplyMouseSettings
		});
		list.Add(new RegistryTweak
		{
			Id = "timer-resolution",
			Title = "Global timer resolution",
			Description = "Lets games and apps run the Windows system clock at its highest resolution across the whole PC, so the scheduler wakes threads on time instead of a few milliseconds late. Smooths frame pacing and shaves input delay. Takes effect after a restart.",
			Glyph = "\ue916",
			Impact = TweakImpact.High,
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Recommended = !SmartDetect.IsLaptop,
			Keywords = "timer resolution latency delay scheduler frame pacing 0.5ms no delay",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel", "GlobalTimerResolutionRequests", RegistryValueKind.DWord, 1, 0)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "input-reducer",
			Title = "Input lag reducer",
			Description = "Shrinks the mouse and keyboard input buffers (data queue size) from the Windows default of 100 down to 20, so your clicks and key presses spend less time sitting in a queue before the game sees them. Takes effect after a restart. If inputs ever feel dropped under very heavy load, turn it back off.",
			Glyph = "\ue962",
			Category = "Input",
			Impact = TweakImpact.High,
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Recommended = false,
			Risk = TweakRisk.Moderate,
			Keywords = "input lag delay mouse keyboard data queue size buffer latency reducer",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Services\\mouclass\\Parameters", "MouseDataQueueSize", RegistryValueKind.DWord, 20, 100),
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Services\\kbdclass\\Parameters", "KeyboardDataQueueSize", RegistryValueKind.DWord, 20, 100)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "power-throttling",
			Title = "Turn off power throttling",
			Description = "Stops Windows slowing down apps it thinks are in the background (\"efficiency mode\"), so your game launcher, Discord or OBS keep full CPU speed. Uses a little more power, so it's not recommended on laptops running on battery.",
			Glyph = "\ue945",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Recommended = !SmartDetect.IsLaptop,
			Keywords = "efficiency mode ecoqos cpu throttle",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling", "PowerThrottlingOff", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "foreground-boost",
			Title = "Prioritize the active window",
			Description = "Gives the window you're using (your game) a bigger share of CPU time than background programs, with shorter, more responsive time slices. Same idea as Windows' \"best performance of programs\" option; the difference is small but free.",
			Glyph = "\ue7c4",
			Category = "Performance",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "win32priorityseparation cpu scheduling priority",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\PriorityControl", "Win32PrioritySeparation", RegistryValueKind.DWord, 38, 2)
			}
		});
		list.Add(new PowerSettingTweak("usb-suspend", "Turn off USB power saving", "Stops Windows putting USB ports to sleep to save power, which can make mice, headsets and controllers stutter or briefly disconnect. Changes only your current power plan.", "2a737441-1930-4402-8d77-b2bebba308a3", "48e6b7a6-50f5-4782-a5d4-53bb8f07e226", 0, 1)
		{
			Glyph = "\ue88e",
			Keywords = "usb selective suspend mouse headset controller disconnect"
		});
		list.Add(new PowerSettingTweak("pcie-power", "Turn off PCI Express power saving", "Keeps the link to your graphics card and SSD at full speed instead of dropping into power-saving states between bursts of work. Can smooth out small stutters. Changes only your current power plan.", "501a4d13-42af-4429-9fd1-a8218c268e20", "ee12f906-d277-404b-b6da-e5fa1a576df5", 0, 1)
		{
			Glyph = "\ue950",
			Impact = TweakImpact.Low,
			Keywords = "aspm link state power management gpu ssd stutter"
		});
		list.Add(new RegistryTweak
		{
			Id = "faster-shutdown",
			Title = "Faster shutdown and frozen-app handling",
			Description = "Windows waits 2 seconds instead of up to 20 for slow or frozen apps before offering to close them, at shutdown and when an app stops responding. Apps with unsaved work still get to ask you.",
			Glyph = "\ue7e8",
			Category = "Performance",
			Impact = TweakImpact.Low,
			Keywords = "hung app timeout wait to kill shutdown",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Control Panel\\Desktop", "WaitToKillAppTimeout", RegistryValueKind.String, "2000", null),
				new RegSetting("HKCU\\Control Panel\\Desktop", "HungAppTimeout", RegistryValueKind.String, "2000", null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "svchost-split",
			Title = "Group Windows services into fewer processes",
			Description = "Windows normally runs each background service in its own svchost.exe. This groups them, which saves a little memory and tidies Task Manager. The speed difference is small, and if one grouped service crashes it can take others with it.",
			Glyph = "\ue912",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Risk = TweakRisk.Advanced,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "svchost memory ram split threshold",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control", "SvcHostSplitThresholdInKB", RegistryValueKind.DWord, (int)Math.Min(2147483647uL, SystemInfo.Memory().TotalBytes / 1024), 3670016)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "mmcss-games",
			Title = "Give games top priority in the multimedia scheduler",
			Description = "Many games ask Windows' multimedia scheduler (MMCSS) to look after their rendering and audio threads. This raises the \"Games\" profile from medium to high CPU and disk priority, so those threads are less likely to be interrupted by background work. Games that don't use the scheduler aren't affected.",
			Glyph = "\ue7fc",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Keywords = "mmcss multimedia class scheduler games priority scheduling category sfio gpu priority",
			Settings = new RegSetting[4]
			{
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "Priority", RegistryValueKind.DWord, 6, 2),
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "Scheduling Category", RegistryValueKind.String, "High", "Medium"),
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "SFIO Priority", RegistryValueKind.String, "High", "Normal"),
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "GPU Priority", RegistryValueKind.DWord, 8, 8)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "system-responsiveness",
			Title = "Reserve less CPU for background tasks",
			Description = "While games and media play, Windows keeps 20% of CPU time free for background work. This lowers that to 10%, the least Windows allows, leaving more for the game.",
			Glyph = "\ue9d9",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Impact = TweakImpact.Low,
			Keywords = "system responsiveness mmcss cpu reserve background",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile", "SystemResponsiveness", RegistryValueKind.DWord, 10, 20)
			}
		});
		list.Add(new LargeRamRegistryTweak
		{
			Id = "paging-executive",
			Title = "Keep Windows' core in memory",
			Description = "Stops Windows moving its own kernel and driver code out to the page file when memory gets tight, so it never has to be read back from disk mid-game. Only offered with 16 GB of RAM or more, where it costs nothing noticeable.",
			Glyph = "\ue964",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Risk = TweakRisk.Advanced,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "disable paging executive kernel memory page file ram",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management", "DisablePagingExecutive", RegistryValueKind.DWord, 1, 0)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "transparency",
			Title = "Turn off transparency",
			Description = "Removes the see-through blur on the taskbar, Start and windows. Frees a little GPU work all the time, even while you game.",
			Glyph = "\ue790",
			Category = "System",
			Impact = TweakImpact.Low,
			Keywords = "blur acrylic mica visual effects",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", RegistryValueKind.DWord, 0, 1)
			},
			AfterChange = () =>
			{
				Native.BroadcastSettingChange("ImmersiveColorSet");
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "animations",
			Title = "Turn off window animations",
			Description = "Windows open, close and minimise instantly instead of playing an animation, and the taskbar stops animating. Makes the whole PC feel snappier.",
			Glyph = "\ue916",
			Category = "System",
			Impact = TweakImpact.Low,
			Keywords = "visual effects minimize maximize",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Control Panel\\Desktop\\WindowMetrics", "MinAnimate", RegistryValueKind.String, "0", "1"),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", RegistryValueKind.DWord, 0, 1)
			},
			AfterChange = ApplyAnimationSettings
		});
		list.Add(new RegistryTweak
		{
			Id = "background-apps",
			Title = "Stop Store apps running in the background",
			Description = "Apps from the Microsoft Store stop running when you've closed them, so they can't use CPU, RAM or network mid-game. Those apps (e.g. Phone Link, WhatsApp) won't notify you while closed.",
			Glyph = "\ue9f5",
			Category = "System",
			NeedsAdmin = true,
			Risk = TweakRisk.Moderate,
			Keywords = "background apps uwp ram",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", RegistryValueKind.DWord, 1, null),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy", "LetAppsRunInBackground", RegistryValueKind.DWord, 2, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "web-search",
			Title = "Turn off web results in Start search",
			Description = "Start menu search only looks on your PC instead of also asking Bing, so results come up faster and nothing is sent online.",
			Glyph = "\ue721",
			Category = "System",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Sign out or restart to finish",
			Impact = TweakImpact.Low,
			Keywords = "bing start menu search privacy",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Policies\\Microsoft\\Windows\\Explorer", "DisableSearchBoxSuggestions", RegistryValueKind.DWord, 1, null),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Search", "BingSearchEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "menu-speed",
			Title = "Faster menus",
			Description = "Right-click menus and sub-menus open straight away instead of waiting 0.4 seconds. Makes Windows feel noticeably quicker.",
			Glyph = "\ue700",
			Category = "System",
			Impact = TweakImpact.Low,
			Keywords = "menushowdelay snappy",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Desktop", "MenuShowDelay", RegistryValueKind.String, "100", "400")
			},
			AfterChange = () =>
			{
				Native.SystemParametersInfo(107u, (uint)ReadInt("HKCU\\Control Panel\\Desktop", "MenuShowDelay", 400), IntPtr.Zero, 2u);
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "widgets",
			Title = "Turn off Widgets",
			Description = "Removes the Widgets board (news and weather) and stops it loading its feed in the background, which uses RAM and network while you play.",
			Glyph = "\ue8a9",
			Category = "System",
			NeedsAdmin = false,
			NeedsRestart = true,
			RestartNote = "If the Widgets button is still on the taskbar, sign out or use Restart Explorer on the Customize page",
			Keywords = "news interests weather webview ram taskbar button",
			AfterChange = Native.RefreshShell,
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarDa", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Dsh", "AllowNewsAndInterests", RegistryValueKind.DWord, 0, null, MissingMeansOn: false, Optional: true)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "tips-ads",
			Title = "Turn off tips, ads and suggested apps",
			Description = "Stops Windows showing tips and \"suggestions\", and stops it quietly installing promoted apps and games in the background.",
			Glyph = "\ue7e7",
			Category = "System",
			Impact = TweakImpact.Low,
			Keywords = "ads suggestions candy crush bloat consumer features",
			Settings = new RegSetting[6]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SilentInstalledAppsEnabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SoftLandingEnabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338388Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-310093Enabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "folder-discovery",
			Title = "Open big folders faster",
			Description = "File Explorer normally inspects every file in a folder to guess whether it's full of pictures, music or videos before showing it, which makes large folders (like game libraries) slow to open. This turns the guessing off; every folder uses the normal view.",
			Glyph = "\ue8b7",
			Category = "System",
			Impact = TweakImpact.Low,
			Keywords = "file explorer folder type discovery slow folders bags allfolders",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Classes\\Local Settings\\Software\\Microsoft\\Windows\\Shell\\Bags\\AllFolders\\Shell", "FolderType", RegistryValueKind.String, "NotSpecified", null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "ad-id",
			Title = "Turn off advertising ID",
			Description = "Apps can no longer use your Windows advertising ID to show you personalized ads or track you across apps.",
			Glyph = "\ue8d7",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "ads tracking advertising",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "telemetry-min",
			Title = "Send only required diagnostic data",
			Description = "Windows sends only the \"required\" diagnostic data, the lowest level Windows Home and Pro allow, instead of optional data about the apps and websites you use.",
			Glyph = "\ue9d9",
			Category = "Privacy",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "telemetry diagnostics data collection",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection", "AllowTelemetry", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new ServiceTweak("diagtrack", "Turn off the diagnostics tracking service", "Stops the Connected User Experiences and Telemetry service, which collects and uploads diagnostic data in the background. Some feedback features stop working.", "DiagTrack")
		{
			Category = "Privacy",
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Glyph = "\ue9d9",
			Keywords = "telemetry connected user experiences service"
		});
		list.Add(new ServiceTweak("wap-push", "Turn off WAP push message routing", "Stops the Device Management WAP Push service, which mostly routes diagnostic and device-management messages. Home PCs that aren't managed by a work or school don't need it.", "dmwappushservice")
		{
			Category = "Privacy",
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Glyph = "\ue8bd",
			Keywords = "telemetry dmwappushservice service"
		});
		list.Add(new RegistryTweak
		{
			Id = "tailored",
			Title = "Turn off tailored experiences",
			Description = "Microsoft stops using your diagnostic data to show you personalized tips, ads and recommendations.",
			Glyph = "\ue8d7",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "personalized recommendations ads",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "activity-history",
			Title = "Turn off activity history",
			Description = "Windows stops recording the apps, files and websites you use, and stops uploading that history to Microsoft.",
			Glyph = "\ue81c",
			Category = "Privacy",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "timeline activity feed history",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "EnableActivityFeed", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "PublishUserActivities", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\System", "UploadUserActivities", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "feedback",
			Title = "Stop feedback requests",
			Description = "Windows stops popping up \"How likely are you to recommend Windows?\" surveys and feedback notifications.",
			Glyph = "\ue8bd",
			Category = "Privacy",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "feedback hub survey siuf notifications",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Siuf\\Rules", "NumberOfSIUFInPeriod", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection", "DoNotShowFeedbackNotifications", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "inking",
			Title = "Turn off typing and inking personalization",
			Description = "Windows stops learning from what you type and write to personalize suggestions, and stops sending that typing data to Microsoft.",
			Glyph = "\ue70f",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "keyboard handwriting pen typing data",
			Settings = new RegSetting[4]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\InputPersonalization", "RestrictImplicitInkCollection", RegistryValueKind.DWord, 1, 0),
				new RegSetting("HKCU\\Software\\Microsoft\\InputPersonalization", "RestrictImplicitTextCollection", RegistryValueKind.DWord, 1, 0),
				new RegSetting("HKCU\\Software\\Microsoft\\InputPersonalization\\TrainedDataStore", "HarvestContacts", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Personalization\\Settings", "AcceptedPrivacyPolicy", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "online-speech",
			Title = "Turn off online speech recognition",
			Description = "Your voice is no longer sent to Microsoft's cloud for speech recognition. Voice typing (Win + H) and voice access stop working until you turn it back on.",
			Glyph = "\ue720",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "voice microphone speech cloud",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Speech_OneCore\\Settings\\OnlineSpeechPrivacy", "HasAccepted", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "app-tracking",
			Title = "Turn off app launch tracking",
			Description = "Windows stops keeping track of which apps you open. The \"Most used\" list in Start and search goes away.",
			Glyph = "\ue81c",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "start menu most used tracking",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_TrackProgs", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "location",
			Title = "Turn off location for all apps",
			Description = "Blocks Windows and every app from using your location. Weather, Maps, Find My Device and automatic time zone stop working.",
			Glyph = "\ue81d",
			Category = "Privacy",
			NeedsAdmin = true,
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "gps location tracking",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\location", "Value", RegistryValueKind.String, "Deny", "Allow")
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "typing-insights",
			Title = "Turn off typing insights",
			Description = "Stops Windows recording statistics about your typing (words per minute, autocorrect use, suggestions) for its \"Typing insights\" page.",
			Glyph = "\ue765",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "typing insights keyboard statistics privacy",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Input\\Settings", "InsightsEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "app-diagnostics",
			Title = "Stop apps reading other apps' diagnostic info",
			Description = "By default any app can ask Windows for diagnostic details about the other apps you run. This turns that permission off (Settings > Privacy > App diagnostics).",
			Glyph = "\ue9d9",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Keywords = "app diagnostics permission privacy capability",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\appDiagnostics", "Value", RegistryValueKind.String, "Deny", "Allow")
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "explorer-recent",
			Title = "Stop tracking recently opened files",
			Description = "File Explorer's Home, the Start menu and taskbar jump lists stop showing (and recording) the files and folders you opened recently. Your files are untouched; only the history is hidden.",
			Glyph = "\ue81c",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "recent files frequent folders quick access jump lists history explorer start trackdocs",
			AfterChange = Native.RefreshShell,
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer", "ShowRecent", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer", "ShowFrequent", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_TrackDocs", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(Look("dark-mode", "Dark mode", "Switches Windows and apps that follow it to the dark theme.", "\ue708", "theme black night", () =>
		{
			Native.BroadcastSettingChange("ImmersiveColorSet");
		}, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", RegistryValueKind.DWord, 0, 1), new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "SystemUsesLightTheme", RegistryValueKind.DWord, 0, 1)));
		list.Add(Look("file-extensions", "Show file extensions", "Shows endings like .exe and .zip on file names, so you can see what a file really is and spot fake ones.", "\ue8a5", "explorer extension exe", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "HideFileExt", RegistryValueKind.DWord, 0, 1)));
		list.Add(Look("hidden-files", "Show hidden files", "File Explorer shows hidden files and folders, like AppData.", "\ue890", "explorer hidden appdata", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Hidden", RegistryValueKind.DWord, 1, 2)));
		list.Add(Look("this-pc", "Open File Explorer to This PC", "File Explorer opens on This PC (your drives) instead of Home.", "\ue977", "explorer home quick access", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "LaunchTo", RegistryValueKind.DWord, 1, null)));
		list.Add(new ClassicContextMenuTweak());
		list.Add(new RegistryTweak
		{
			Id = "taskbar-left",
			Title = "Taskbar icons on the left",
			Description = "Moves the Start button and taskbar icons to the left, like Windows 10.",
			Glyph = "\ue8e4",
			Category = "Customize",
			Recommended = false,
			Impact = TweakImpact.Low,
			MinBuild = 22000,
			Keywords = "taskbar alignment start button",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAl", RegistryValueKind.DWord, 0, 1)
			},
			AfterChange = Native.RefreshShell
		});
		list.Add(Look("taskview-button", "Hide the Task View button", "Removes the Task View button from the taskbar. Win + Tab still opens it.", "\ue7c4", "taskbar task view", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowTaskViewButton", RegistryValueKind.DWord, 0, 1)));
		list.Add(Look("search-box", "Hide the taskbar search box", "Removes the search box from the taskbar. Start still searches as soon as you type.", "\ue721", "taskbar search", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Search", "SearchboxTaskbarMode", RegistryValueKind.DWord, 0, null)));
		list.Add(new RegistryTweak
		{
			Id = "clock-seconds",
			Title = "Show seconds on the taskbar clock",
			Description = "The taskbar clock shows seconds as well as hours and minutes.",
			Glyph = "\ue917",
			Category = "Customize",
			Recommended = false,
			Impact = TweakImpact.Low,
			MinBuild = 22621,
			Keywords = "clock time taskbar",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowSecondsInSystemClock", RegistryValueKind.DWord, 1, 0)
			},
			AfterChange = Native.RefreshShell
		});
		list.Add(new RegistryTweak
		{
			Id = "end-task",
			Title = "\"End task\" on the taskbar",
			Description = "Adds End task when you right-click an app on the taskbar, so you can close a frozen game without opening Task Manager.",
			Glyph = "\ue711",
			Category = "Customize",
			Recommended = false,
			Impact = TweakImpact.Low,
			MinBuild = 22631,
			Keywords = "kill frozen game task manager taskbar",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\TaskbarDeveloperSettings", "TaskbarEndTask", RegistryValueKind.DWord, 1, 0)
			},
			AfterChange = Native.RefreshShell
		});
		list.Add(Look("lock-screen-tips", "Turn off lock screen tips and ads", "Removes the fun facts, tips and promotions Windows puts on the lock screen.", "\ue72e", "lock screen spotlight ads", null, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", RegistryValueKind.DWord, 0, 1), new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338387Enabled", RegistryValueKind.DWord, 0, 1)));
		list.Add(new RegistryTweak
		{
			Id = "notifications-off",
			Title = "Turn off notification pop-ups",
			Description = "Stops all notification pop-ups; they still collect in the notification centre. If you only want quiet while gaming, Windows' Do Not Disturb also works.",
			Glyph = "\ue7e7",
			Category = "Customize",
			Recommended = false,
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Keywords = "toast notifications do not disturb focus",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications", "ToastEnabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(Look("start-recommended", "Turn off Start menu suggestions", "Removes tips, app suggestions and account reminders from the Start menu's Recommended section.", "\ue8fc", "start menu recommended suggestions tips iris account notifications", Native.RefreshShell, new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_IrisRecommendations", RegistryValueKind.DWord, 0, null), new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_AccountNotifications", RegistryValueKind.DWord, 0, null)));
		list.Add(new ServiceTweak("svc-sysmain", "Turn off SysMain (Superfetch)", "Stops Windows preloading apps into memory. On an SSD the speed benefit is tiny, and turning it off cuts background disk and RAM use. On a hard drive, leave it on.", "SysMain")
		{
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue964",
			Keywords = "superfetch prefetch ram disk sysmain"
		});
		list.Add(new ServiceTweak("svc-wsearch", "Turn off search indexing", "Stops Windows constantly indexing your files in the background. Start and File Explorer search still work but get slower at finding files, and Outlook search may stop working.", "WSearch")
		{
			Risk = TweakRisk.Advanced,
			Recommended = false,
			Glyph = "\ue721",
			Keywords = "windows search index disk wsearch"
		});
		list.Add(new ServiceTweak("svc-spooler", "Turn off printing", "Stops the Print Spooler service. Only do this if you never print; it also turns off \"Microsoft Print to PDF\".", "Spooler")
		{
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue749",
			Keywords = "printer print spooler pdf"
		});
		list.Add(new ServiceTweak("svc-xbox", "Turn off Xbox services", "Stops Xbox sign-in, cloud saves and Xbox networking. Leave these on if you play Game Pass, Microsoft Store or Xbox app games (like Minecraft Bedrock or Forza).", "XblAuthManager", "XblGameSave", "XboxNetApiSvc")
		{
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue7fc",
			Keywords = "xbox live game pass xblauthmanager"
		});
		list.Add(new ServiceTweak("svc-maps", "Turn off Downloaded Maps Manager", "Stops the service that updates offline maps for the Maps app. Nothing else uses it.", "MapsBroker")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue707",
			Keywords = "maps mapsbroker"
		});
		list.Add(new ServiceTweak("svc-wer", "Turn off Windows Error Reporting", "Windows stops collecting crash reports and sending them to Microsoft. Crashes still show their normal error message.", "WerSvc")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue7ba",
			Keywords = "crash reports wer"
		});
		list.Add(new ServiceTweak("svc-retaildemo", "Turn off Retail Demo service", "Only used on display PCs in shops. Nothing on a home PC needs it.", "RetailDemo")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue719",
			Keywords = "shop store demo"
		});
		list.Add(new ServiceTweak("svc-geolocation", "Turn off the location service", "Stops the Geolocation service, so nothing can find your location. Weather, Maps and automatic time zone stop working.", "lfsvc")
		{
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue81d",
			Keywords = "gps location lfsvc"
		});
		list.Add(new ServiceTweak("svc-fax", "Turn off Fax", "Stops the Fax service. You almost certainly don't send faxes from this PC.", "Fax")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue749",
			Keywords = "fax"
		});
		list.Add(new ServiceTweak("svc-trkwks", "Turn off link tracking", "Stops the Distributed Link Tracking service, which runs all the time to keep shortcuts working when files move between computers on a work network. Home PCs don't need it.", "TrkWks")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue71b",
			Keywords = "distributed link tracking trkwks shortcuts service"
		});
		list.Add(new ServiceTweak("svc-insider", "Turn off the Windows Insider service", "Only needed if you join the Windows Insider programme to test preview builds of Windows. Normal Windows updates aren't affected.", "wisvc")
		{
			Impact = TweakImpact.Low,
			Glyph = "\ue9f5",
			Keywords = "windows insider preview wisvc service"
		});
		list.Add(new ServiceTweak("svc-hotspot", "Turn off Mobile hotspot", "Stops the service that lets this PC share its internet connection as a Wi-Fi hotspot. Leave it on if you share your connection with a phone or console.", "icssvc")
		{
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue704",
			Keywords = "mobile hotspot internet sharing icssvc service"
		});
		list.Add(new ServiceTweak("svc-parental", "Turn off Parental Controls", "Stops the Microsoft Family Safety monitoring service. Leave it on if this PC is used by a child account with family limits.", "WpcMonSvc")
		{
			Impact = TweakImpact.Low,
			Recommended = false,
			Glyph = "\ue716",
			Keywords = "parental controls family safety wpcmonsvc service"
		});
		list.Add(new RegistryTweak
		{
			Id = "storage-sense",
			Title = "Automatic clean-up (Storage Sense)",
			Description = "Windows' own cleaner runs by itself when your drive gets low on space, clearing temp files and old Recycle Bin items so you don't have to remember.",
			Glyph = "\ueda2",
			Category = "Clean",
			Recommended = false,
			Impact = TweakImpact.Low,
			Keywords = "storage sense disk space automatic",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\StorageSense\\Parameters\\StoragePolicy", "01", RegistryValueKind.DWord, 1, 0)
			}
		});
		list.Add(new HibernationTweak
		{
			Risk = TweakRisk.Moderate,
			Keywords = "hiberfil disk space fast startup"
		});
		list.Add(new RegistryTweak
		{
			Id = "delivery-optimization",
			Title = "Stop uploading updates to other PCs",
			Description = "Windows normally shares the updates you've downloaded with strangers' PCs over the internet, using your upload in the background and causing lag spikes. With this on, updates come straight from Microsoft only. Windows Settings will say the option is managed by your organization while it's on.",
			Glyph = "\ue898",
			Category = "Network",
			NeedsAdmin = true,
			Keywords = "delivery optimization upload bandwidth ping lag",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", "DODownloadMode", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new TcpAckTweak
		{
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Keywords = "nagle tcpackfrequency tcpnodelay ping wow minecraft packet combining"
		});
		list.Add(new PacketCoalescingTweak());
		list.Add(new RegistryTweak
		{
			Id = "network-throttling",
			Title = "Turn off network throttling",
			Description = "When games or media play, Windows caps how many network packets non-media programs can handle each millisecond (a limit from slower PCs). This removes the cap so your game's traffic is never held back.",
			Glyph = "\ue701",
			Category = "Network",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Keywords = "network throttling index mmcss packets ping latency",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile", "NetworkThrottlingIndex", RegistryValueKind.DWord, -1, 10)
			}
		});
		list.Add(new AdapterOptionTweak("interrupt-moderation", "Turn off interrupt moderation", "Network adapters normally wait a moment to bundle several packets into one CPU interrupt. Turning that off hands each packet over the moment it arrives: slightly lower latency, slightly more CPU use. Changes every adapter that has the option (usually Ethernet). Your connection drops for a few seconds while the adapter restarts.", "0", "1", "*InterruptModeration")
		{
			Glyph = "\ue839",
			Keywords = "interrupt moderation network adapter latency ethernet ping"
		});
		list.Add(new AdapterOptionTweak("lso-off", "Turn off Large Send Offload", "Large Send Offload lets the adapter split big uploads itself. On some adapters, Realtek especially, it causes latency spikes while uploading. Turning it off moves that work back to Windows. Changes every adapter that has the option. Your connection drops for a few seconds while the adapter restarts.", "0", "1", "*LsoV2IPv4", "*LsoV2IPv6")
		{
			Glyph = "\ue898",
			Keywords = "large send offload lso tso network adapter upload latency spikes realtek ethernet"
		});
		list.Add(new RegistryTweak
		{
			Id = "update-bandwidth",
			Title = "Limit background update downloads",
			Description = "Caps Windows Update and Store downloads that run in the background at 10% of your connection, so a big update can't flood your internet and spike your ping mid-match. Downloads you start yourself still run at full speed. Windows Settings will say the option is managed by your organization while it's on.",
			Glyph = "\ue896",
			Category = "Background",
			NeedsAdmin = true,
			Impact = TweakImpact.Medium,
			Keywords = "delivery optimization bandwidth limit background download windows update ping lag spikes",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", "DOPercentageMaxBackgroundBandwidth", RegistryValueKind.DWord, 10, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "edge-background",
			Title = "Stop Microsoft Edge running in the background",
			Description = "Edge normally preloads itself when Windows starts (Startup boost) and keeps running after you close it, using memory and CPU. This stops both; Edge just takes a moment longer to open. Edge will say it's managed by your organization while it's on.",
			Glyph = "\ue774",
			Category = "Background",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "edge startup boost background browser memory ram",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "StartupBoostEnabled", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge", "BackgroundModeEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new TelemetryTasksTweak());
		list.Add(new RegistryTweak
		{
			Id = "search-highlights",
			Title = "Turn off search highlights",
			Description = "Stops the Start menu and search box downloading daily \"highlights\" from the internet: illustrations, trending searches and news. Search still finds your apps, files and settings the same as before.",
			Glyph = "\ue721",
			Category = "Background",
			Impact = TweakImpact.Low,
			Keywords = "search highlights start menu dynamic search box trending news bing",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings", "IsDynamicSearchBoxEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "startup-delay",
			Title = "Start your startup apps right away",
			Description = "Windows waits about 10 seconds after you sign in before it starts the apps in your Startup list. This removes the wait, so Discord, Steam and the rest are ready sooner. If signing in feels sluggish with lots of startup apps, turn it back off.",
			Glyph = "\ue7e8",
			Category = "Background",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "startup delay apps sign in boot serialize",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "StartupDelayInMSec", RegistryValueKind.DWord, 0, null),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "WaitForIdleState", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "maintenance-wake",
			Title = "Don't wake the PC for maintenance",
			Description = "Windows schedules its daily maintenance (updates, scans and drive optimisation) for the middle of the night and can wake your PC from sleep to do it. This stops the wake-ups; maintenance still runs whenever the PC is on and idle.",
			Glyph = "\ue708",
			Category = "Background",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Keywords = "automatic maintenance wake up sleep night",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Schedule\\Maintenance", "WakeUp", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new NicPowerSavingTweak());
		list.Add(new MemoryCompressionTweak());
		list.Add(new RegistryTweak
		{
			Id = "last-access",
			Title = "Stop recording when files were last opened",
			Description = "Every time a file is read, Windows also writes down when it was last opened. Games read thousands of files, so that's a lot of tiny extra disk writes. Turning it off is safe; only a few backup tools that sort by \"last opened\" dates notice.",
			Glyph = "\ue8b7",
			Category = "Background",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			Impact = TweakImpact.Low,
			Keywords = "ntfs last access timestamp disk writes fsutil disablelastaccess",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsDisableLastAccessUpdate", RegistryValueKind.DWord, 1, -2147483646)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "fast-startup",
			Title = "Turn off fast startup",
			Description = "With fast startup, \"Shut down\" really hibernates part of Windows, so drivers and memory are never fully reset and glitches carry over to the next session. Turning it off makes every shutdown a clean start. Your PC takes a few seconds longer to boot. (\"Restart\" is always a clean start either way.)",
			Glyph = "\ue72c",
			Category = "Background",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "fast startup hiberboot shutdown boot hybrid",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power", "HiberbootEnabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "instant-hover",
			Title = "Instant hover",
			Description = "Tooltips, hover previews and menus that open when you hover react after 10 ms instead of waiting 0.4 seconds. Applies straight away.",
			Glyph = "\ue962",
			Category = "Input",
			Impact = TweakImpact.Low,
			Keywords = "mouse hover time delay tooltip zero 0 delay instant",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Mouse", "MouseHoverTime", RegistryValueKind.String, "10", "400")
			},
			AfterChange = () =>
			{
				Native.SystemParametersInfo(103u, (uint)ReadInt("HKCU\\Control Panel\\Mouse", "MouseHoverTime", 400), IntPtr.Zero, 2u);
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "taskbar-previews",
			Title = "Instant taskbar previews",
			Description = "Window thumbnails pop up the moment you point at an app on the taskbar, instead of after a short wait.",
			Glyph = "\ue7c4",
			Category = "Input",
			NeedsRestart = true,
			RestartNote = "Sign out and back in (or use Restart Explorer on the Customize page) to finish",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "taskbar thumbnail preview hover delay zero 0 delay instant extendeduihovertime",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ExtendedUIHoverTime", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "printscreen-snip",
			Title = "Stop Print Screen opening the Snipping Tool",
			Description = "In Windows 11 the Print Screen key opens the Snipping Tool overlay, which can pull you out of a fullscreen game mid-match. This makes Print Screen copy the screen to the clipboard again, so in-game, Steam and NVIDIA screenshot keys work without interruptions. Win + Shift + S still opens the Snipping Tool.",
			Glyph = "\ue722",
			Category = "Input",
			NeedsRestart = true,
			RestartNote = "Sign out and back in to finish",
			Impact = TweakImpact.Low,
			Keywords = "print screen prtsc snipping tool screenshot keyboard fullscreen alt tab",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Keyboard", "PrintScreenKeyForSnippingEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new LanguageHotkeyTweak
		{
			Id = "language-hotkeys",
			Title = "Stop Alt+Shift and Ctrl+Shift switching keyboard language",
			Description = "With more than one keyboard language installed, pressing Alt+Shift or Ctrl+Shift (easy to hit in games) switches the layout, so your keys suddenly type the wrong letters. This turns those two shortcuts off. You can still switch with Win + Space or the taskbar.",
			Glyph = "\ue765",
			Category = "Input",
			NeedsRestart = true,
			RestartNote = "Sign out and back in to finish",
			Impact = TweakImpact.Medium,
			Keywords = "keyboard language layout switch alt shift ctrl shift hotkey input",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\Keyboard Layout\\Toggle", "Hotkey", RegistryValueKind.String, "3", null),
				new RegSetting("HKCU\\Keyboard Layout\\Toggle", "Language Hotkey", RegistryValueKind.String, "3", null),
				new RegSetting("HKCU\\Keyboard Layout\\Toggle", "Layout Hotkey", RegistryValueKind.String, "3", null)
			}
		});
		list.Add(new PowerSettingTweak("cstates-off", "Disable CPU idle states (C-states)", "Stops Windows letting your CPU cores drop into sleep states (C-states) between bursts of work, so they respond instantly. Can lower latency and smooth frame times in competitive games, but the CPU runs hot and uses a lot more power even when idle, so keep an eye on temperatures. This is the Windows-side switch; your BIOS has its own C-state option too.", new PowerSetting[1]
		{
			new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "5d76a2ca-e8c0-402f-a133-2158492d58ad", 1, 0)
		})
		{
			Category = "Bios",
			Glyph = "\ue950",
			Risk = TweakRisk.Advanced,
			Impact = TweakImpact.Medium,
			Recommended = false,
			DesktopOnly = true,
			Keywords = "c-states cstate idle disable latency bios processor"
		});
		list.Add(new PowerSettingTweak("hidden-power-savings", "Disable hidden power savings", "Your power plan has settings Windows hides from Control Panel that put USB 3 ports, SATA and NVMe drives and the Wi-Fi card into power-saving states between bursts of activity. This keeps them at full power so they never pause to wake up. Uses a little more electricity.", new PowerSetting[6]
		{
			new PowerSetting("2a737441-1930-4402-8d77-b2bebba308a3", "d4e98f31-5ffe-4ce1-be31-1b38b384c009", 0, 2),
			new PowerSetting("0012ee47-9041-4b5d-9b77-535fba8b1442", "0b2d69d7-a2a1-449c-9680-f91c70521c60", 0, 3),
			new PowerSetting("0012ee47-9041-4b5d-9b77-535fba8b1442", "d639518a-e56d-4345-8af2-b9f32fb26109", 0, 200),
			new PowerSetting("0012ee47-9041-4b5d-9b77-535fba8b1442", "d3d55efd-c1ff-424e-9dc3-441be7833010", 0, 2000),
			new PowerSetting("0012ee47-9041-4b5d-9b77-535fba8b1442", "6738e2c4-e8a5-4a42-b16a-e040e769756e", 0, 1200),
			new PowerSetting("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1", "12bbebe6-58d6-4636-95bb-3217ef867c1a", 0, 0)
		})
		{
			Category = "Bios",
			Glyph = "\ue945",
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = !SmartDetect.IsLaptop,
			Keywords = "hidden power saving usb3 link power ahci hipm dipm nvme idle wifi power save"
		});
		list.Add(new PowerSettingTweak("core-parking-off", "Keep all CPU cores awake", "Windows normally parks (switches off) CPU cores it thinks aren't needed, and waking them takes a moment. This keeps every core ready. The Ultimate Performance plan already does this.", new PowerSetting[1]
		{
			new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "0cc5b647-c1df-4637-891a-dec35c318583", 100, 10)
		})
		{
			Category = "Bios",
			Glyph = "\ue950",
			Impact = TweakImpact.Medium,
			Recommended = !SmartDetect.IsLaptop,
			Keywords = "core parking cpu cores unpark"
		});
		list.Add(new PowerSettingTweak("min-cpu-state", "Keep the CPU at full speed", "Sets the minimum processor state to 100%, so the CPU never clocks down when it's lightly loaded and never has to ramp back up when a game needs it. More heat and power use at idle.", new PowerSetting[1]
		{
			new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "893dee8e-2bef-41e0-89c6-b55d0929964c", 100, 5)
		})
		{
			Category = "Bios",
			Glyph = "\ue9d9",
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Medium,
			Recommended = false,
			DesktopOnly = true,
			Keywords = "minimum processor state cpu clock speed 100"
		});
		list.Add(new DevicePowerTweak("controller-power", "Stop Windows turning off controllers, mice and keyboards", "Windows can power down wired controllers, mice and keyboards to save energy and wake them when you touch them, which can eat your first input or cause short drop-outs. This unticks \"Allow the computer to turn off this device to save power\" for every USB controller, mouse and keyboard plugged in now. Plug a new one in later? Turn this off and on again to include it.", "$_.InstanceId -like 'USB\\*' -and @('HIDClass','XnaComposite','XboxComposite','XboxGip') -contains $_.Class", "No wired controller, mouse or keyboard with a power setting was found")
		{
			Glyph = "\ue7fc",
			Impact = TweakImpact.High,
			Keywords = "controller gamepad xbox playstation dualsense ds4 mouse keyboard usb power management allow the computer to turn off this device input delay drop out disconnect 0 delay zero"
		});
		list.Add(new DevicePowerTweak("usb-hub-power", "Stop Windows turning off USB hubs", "Your controller, mouse and headset all sit behind a USB hub inside your PC. Windows can power those hubs down when it thinks they're idle, briefly cutting off everything plugged into them. This keeps every USB hub, including the built-in root hubs, always on. Uses a tiny bit more power.", "$_.Class -eq 'USB' -and ($_.InstanceId -like 'USB\\ROOT_HUB*' -or $_.FriendlyName -like '*Hub*')", "No USB hubs with a power setting were found")
		{
			Glyph = "\ue88e",
			Keywords = "usb hub root hub power management controller disconnect stutter selective suspend"
		});
		list.Add(new DevicePowerTweak("bluetooth-power", "Stop Windows turning off Bluetooth", "Wireless controllers (Xbox, DualSense, Switch Pro) and headsets that use Bluetooth go through your PC's Bluetooth adapter. If Windows powers that adapter down to save energy, controllers lag or disconnect mid-game. This keeps it always on.", "$_.Class -eq 'Bluetooth' -and $_.InstanceId -like 'USB\\*'", "No Bluetooth adapter with a power setting was found")
		{
			Glyph = "\ue702",
			Keywords = "bluetooth wireless controller dualsense xbox switch pro headset disconnect lag power management"
		});
		list.Add(new RegistryTweak
		{
			Id = "gamebar-startup-panel",
			Title = "Stop Game Bar tips popping up in games",
			Description = "Stops the \"Press Win + G to open Game Bar\" message that Windows shows when a game starts, which can steal focus for a moment. Game Bar itself still works.",
			Glyph = "\ue7e7",
			Category = "Controller",
			Impact = TweakImpact.Low,
			Keywords = "game bar tips popup notification startup panel xbox overlay",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\GameBar", "ShowStartupPanel", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "global-timer-resolution",
			Title = "Keep games' precise timing when they're in the background",
			Description = "Many games and tools ask Windows for a 1 ms (or 0.5 ms) timer so their frames and inputs are processed on time. Since Windows 11, Windows quietly ignores that request whenever the game's window is covered or minimized, for example while Discord or a browser is on top. This makes Windows always honour it, like Windows 10 did. Uses slightly more power.",
			Glyph = "\ue916",
			Category = "Performance",
			NeedsAdmin = true,
			NeedsRestart = true,
			RestartNote = "Restart your PC to finish",
			MinBuild = 22000,
			Risk = TweakRisk.Moderate,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "timer resolution globaltimerresolutionrequests 0.5ms 1ms latency input delay frame pacing 0 delay zero",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel", "GlobalTimerResolutionRequests", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "instant-peek",
			Title = "Instant desktop peek",
			Description = "Pointing at the very right edge of the taskbar shows the desktop straight away instead of after half a second. Needs \"Peek at desktop\" turned on in taskbar settings.",
			Glyph = "\ue7f4",
			Category = "Input",
			NeedsRestart = true,
			RestartNote = "Sign out and back in (or use Restart Explorer on the Customize page) to finish",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "peek desktop aero hover delay zero 0 delay instant desktoplivepreviewhovertime",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "DesktopLivePreviewHoverTime", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new PowerSettingTweak("active-cooling", "Active cooling (fans before throttle)", "Tells Windows to speed the fans up to hold your clock speed, instead of quietly slowing the CPU down, when things get warm. Best for desktops and anyone who'd rather hear the fans than lose performance. Most desktops already run this way.", new PowerSetting[1]
		{
			new PowerSetting("54533251-82be-4824-96c1-47b60b740d00", "94d3a615-a899-4ac5-ae2b-e4d8f634367f", 1, 1)
		})
		{
			Category = "Bios",
			Glyph = "\ue945",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "cooling fan policy active passive throttle thermal temperature heat"
		});
		list.Add(new RegistryTweak
		{
			Id = "menu-show-delay",
			Title = "Instant menus",
			Description = "Removes the short delay before menus open, so the Start menu, right-click menus and submenus appear the moment you click. Purely a feel thing, no effect on games.",
			Glyph = "\ue771",
			Category = "Customize",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "menu show delay snappy fast responsive menushowdelay qol",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Control Panel\\Desktop", "MenuShowDelay", RegistryValueKind.String, "0", "400")
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "startup-delay-off",
			Title = "No startup app delay",
			Description = "Windows holds your startup apps back for about ten seconds after you sign in. This removes that wait so they load straight away. The desktop feels a little busier for the first few seconds after a boot.",
			Glyph = "\ue7e8",
			Category = "Customize",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "startup delay boot login apps startupdelayinmsec qol",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "StartupDelayInMSec", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "show-file-extensions",
			Title = "Show file extensions",
			Description = "Makes File Explorer show the ending of every file name (.exe, .cfg, .json and so on). Handy when you're editing configs or mods, and it makes it easier to spot a file pretending to be something it isn't.",
			Glyph = "\ue8a5",
			Category = "Customize",
			NeedsRestart = true,
			RestartNote = "Restart Explorer on the Customize page to finish",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "file extensions explorer hidefileext show hide qol",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "HideFileExt", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "copilot-off",
			Title = "Turn off Windows Copilot",
			Description = "Removes the Copilot button from the taskbar and stops the Copilot assistant loading. Nothing you play needs it, and it's one less thing running in the background.",
			Glyph = "\ue99a",
			Category = "System",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "copilot ai assistant taskbar debloat bloat windows",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Policies\\Microsoft\\Windows\\WindowsCopilot", "TurnOffWindowsCopilot", RegistryValueKind.DWord, 1, 0),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowCopilotButton", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "consumer-features-off",
			Title = "Stop Windows auto-installing promoted apps",
			Description = "Windows quietly installs sponsored apps and games (Candy Crush, TikTok, Spotify and the like) and puts them in your Start menu. This stops that, so the junk you remove on this page stays gone after updates.",
			Glyph = "\ue74c",
			Category = "System",
			NeedsAdmin = true,
			Impact = TweakImpact.Medium,
			Recommended = false,
			Keywords = "consumer features sponsored promoted apps candy crush debloat cloudcontent reinstall",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent", "DisableWindowsConsumerFeatures", RegistryValueKind.DWord, 1, 0)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "lockscreen-ads-off",
			Title = "Turn off lock screen ads and tips",
			Description = "Stops Windows showing Spotlight ads, tips and \"fun facts\" over your lock screen. Your wallpaper and the clock stay exactly as they are.",
			Glyph = "\ue72e",
			Category = "System",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "lock screen ads spotlight tips fun facts debloat contentdeliverymanager",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338387Enabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "start-suggestions-off",
			Title = "Turn off Start menu suggestions",
			Description = "Stops the Start menu suggesting apps to install and showing promoted tiles. Your pinned apps and search stay the same.",
			Glyph = "\ue8fc",
			Category = "System",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "start menu suggestions suggested apps promoted debloat contentdeliverymanager",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338388Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "recall-off",
			Title = "Turn off Recall snapshots",
			Description = "Stops Windows Recall saving screenshots of everything you do. Only Copilot+ PCs have Recall; on other PCs this does nothing.",
			Glyph = "\ue8bd",
			Category = "Privacy",
			MinBuild = 26100,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "recall ai snapshots screenshots copilot+ windowsai debloat",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Policies\\Microsoft\\Windows\\WindowsAI", "DisableAIDataAnalysis", RegistryValueKind.DWord, 1, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "settings-suggestions",
			Title = "Turn off suggestions in Settings",
			Description = "Stops the Settings app showing suggested content and offers, such as Microsoft 365 and Game Pass promotions.",
			Glyph = "\ue713",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "settings suggestions ads promotions offers suggested content debloat",
			Settings = new RegSetting[3]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338393Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-353694Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-353696Enabled", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "finish-setup-nag",
			Title = "Stop \"Let's finish setting up your device\"",
			Description = "Stops the full-screen reminder after updates that pushes you to sign in with a Microsoft account, turn on OneDrive backup or try Microsoft 365.",
			Glyph = "\ue7ba",
			Category = "Privacy",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "finish setup scoobe nag microsoft account onedrive full screen after update debloat",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\UserProfileEngagement", "ScoobeSystemSettingEnabled", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "explorer-sync-ads",
			Title = "Turn off OneDrive ads in File Explorer",
			Description = "Stops File Explorer showing banners that advertise OneDrive and Microsoft 365.",
			Glyph = "\ue8f7",
			Category = "Privacy",
			NeedsRestart = true,
			RestartNote = "Sign out and back in (or use Restart Explorer on the Customize page) to finish",
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "file explorer onedrive ads banner sync provider notifications debloat",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowSyncProviderNotifications", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "ceip-off",
			Title = "Leave the Customer Experience Improvement Program",
			Description = "Stops Windows collecting and sending usage statistics for Microsoft's Customer Experience Improvement Program.",
			Glyph = "\ue9d9",
			Category = "Privacy",
			NeedsAdmin = true,
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "ceip customer experience improvement program sqm usage statistics telemetry debloat",
			Settings = new RegSetting[1]
			{
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\SQMClient\\Windows", "CEIPEnable", RegistryValueKind.DWord, 0, null)
			}
		});
		list.Add(new RegistryTweak
		{
			Id = "gamedvr-off",
			Title = "Turn off Game DVR background recording",
			Description = "Game DVR keeps recording the last few minutes of gameplay in the background so you can save a clip. That recording buffer costs a little performance. This turns it off; Game Bar (Win+G) still opens if you leave it installed.",
			Glyph = "\ue7fc",
			Category = "Gaming",
			NeedsAdmin = true,
			Impact = TweakImpact.Medium,
			Recommended = false,
			Keywords = "game dvr background recording gameconfigstore allowgamedvr clips performance fse",
			Settings = new RegSetting[2]
			{
				new RegSetting("HKCU\\System\\GameConfigStore", "GameDVR_Enabled", RegistryValueKind.DWord, 0, 1),
				new RegSetting("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR", "AllowGameDVR", RegistryValueKind.DWord, 0, 1)
			}
		});
		list.Add(new ServiceTweak("svc-telemetry", "Turn off the telemetry service", "Stops the Connected User Experiences and Telemetry service (DiagTrack) and the WAP Push message service — the main channel Windows uses to send diagnostic and usage data to Microsoft. Nothing you need for gaming depends on them.", "DiagTrack", "dmwappushservice")
		{
			Impact = TweakImpact.Low,
			Recommended = false,
			Keywords = "telemetry diagtrack connected user experiences dmwappushservice data collection debloat service"
		});
		list.AddRange(More());
		list.AddRange(Ultimate());
		list.AddRange(InputExtra());
		return list.Concat(((IEnumerable<(string, string, string)>)GameProfiles.PriorityGames).Select((Func<(string, string, string), Tweak>)(((string Id, string Name, string Exe) g) => new GamePriorityTweak(g.Id, g.Name, g.Exe)))).ToList();
	}

	private static RegistryTweak Look(string id, string title, string description, string glyph, string keywords, Action? after, params RegSetting[] settings)
	{
		return new RegistryTweak
		{
			Id = id,
			Title = title,
			Description = description,
			Glyph = glyph,
			Category = "Customize",
			Recommended = false,
			Impact = TweakImpact.Low,
			Keywords = keywords,
			Settings = settings,
			AfterChange = after
		};
	}

	private static int ReadInt(string key, string name, int fallback)
	{
		if (!int.TryParse(Convert.ToString(RegistryOps.Read(key, name), CultureInfo.InvariantCulture), out var result))
		{
			return fallback;
		}
		return result;
	}

	private static void ApplyMouseSettings()
	{
		int[] pvParam = new int[3]
		{
			ReadInt("HKCU\\Control Panel\\Mouse", "MouseThreshold1", 6),
			ReadInt("HKCU\\Control Panel\\Mouse", "MouseThreshold2", 10),
			ReadInt("HKCU\\Control Panel\\Mouse", "MouseSpeed", 1)
		};
		Native.SystemParametersInfo(4u, 0u, pvParam, 2u);
	}

	private static void ApplyAnimationSettings()
	{
		Native.ANIMATIONINFO pvParam = new Native.ANIMATIONINFO
		{
			cbSize = (uint)Marshal.SizeOf<Native.ANIMATIONINFO>(),
			iMinAnimate = ReadInt("HKCU\\Control Panel\\Desktop\\WindowMetrics", "MinAnimate", 1)
		};
		Native.SystemParametersInfo(73u, pvParam.cbSize, ref pvParam, 2u);
	}
}
