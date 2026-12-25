# Artemis Tweaks 2.3.1

- `src/ArtemisTweaks` is the main app (the 1.2.0 app, now 2.3.0). Its Discord IDs, store links and releases repo are in `src/ArtemisTweaks/IconTweaks.config.json`.
- `src/Artemis.ZeroDelay` is the separate **Artemis Zero Delay** app. `src/Artemis.Core` and `src/Artemis.Library` are only used by Zero Delay and the tests.

## New in 2.3.1
- **Start-up animation** (`src/ArtemisTweaks/IconTweaks/Intro.cs`): the logo draws itself on the desktop with no background, spins twice, then the app fades in. Skipped when Windows' Animation effects setting is off.
- **26 new Ultimate-only tweaks** (48 in total), under BIOS & power, Network, System, Background, Customize, Privacy and Services.
- **Owner panel**: Tweaks (move or pause any tweak), Gifts, Events, App, Discord post, Stats and History tabs, announcement options, names for blocked accounts and page presets. The settings are still one file, `artemis-config.json`. Copies older than 2.3.1 ignore the new options.

## New in 2.3.0
- **ATweaks power plan**: the power plan tweak now makes an "ATweaks" plan from Ultimate Performance, with full CPU speed, all cores awake, aggressive boost, and no USB, PCI Express, Wi-Fi, disk or sleep power saving while plugged in. Turning it off switches back to the old plan.
- **Touchpad delay** tweak under Input.
- **Store links**: Get Premium and Get Ultimate point to the new store pages.
- **Owner panel > Zero Delay app**: the role that unlocks Zero Delay, and its store link. Published with the other settings to `artemis-config.json`.

## Artemis Zero Delay
- 68 input-delay tweaks in 7 groups. Apply zero delay turns on everything except Advanced. Undo all works without the role.
- Keep tweaks applied re-applies your tweaks every minute while it's open. Start with Windows uses a logon task.
- It reads the Discord IDs from `IconTweaks.config.json` and the owner panel's published `artemis-config.json`. It unlocks for the Zero Delay role, and Developers and Owners can always use it.
- It has its own sign-in and undo file in `%LocalAppData%\ArtemisTweaks`.

GitHub Actions builds both: `ArtemisTweaks-2.3.0` and `ArtemisZeroDelay-2.3.0`.

## Installers
`installer/` has Inno Setup scripts for both apps. GitHub Actions builds `ArtemisTweaksSetup.exe` and `ArtemisZeroDelaySetup.exe` (artifact `Installers-2.3.0`).
- Both install to Program Files, add Start menu shortcuts (desktop is optional), and show up in Settings > Apps with Uninstall.
- Uninstalling Artemis Tweaks reminds you to use Restore & Undo first.
- Uninstalling Zero Delay asks whether to undo its tweaks (`--undo-all`) and always removes its start-up task.
