namespace IconTweaks.Core;

public sealed class AppSettings
{
	public bool RestorePointBeforeOptimize { get; set; } = true;

	public bool ConfirmRiskyTweaks { get; set; } = true;

	public bool ShowAdvanced { get; set; }

	public bool AutoCheckUpdates { get; set; } = true;

	public string Theme { get; set; } = "black";

	public string? BackgroundImage { get; set; }

	public double BackgroundDim { get; set; } = 0.5;

	public int BackgroundBlur { get; set; }

	public GameSessionState? GameSession { get; set; }

	public DevSettings Dev { get; set; } = new DevSettings();

	public bool LayoutAsked { get; set; }

	public string LayoutMode { get; set; } = "Advanced";

	public string? SeenAnnouncement { get; set; }

	public string? ProtectedAiKey { get; set; }
}
