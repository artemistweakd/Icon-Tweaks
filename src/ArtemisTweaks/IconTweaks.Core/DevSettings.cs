namespace IconTweaks.Core;

public sealed class DevSettings
{
	public AccountTier? PreviewTier { get; set; }

	public bool ShowTechInfo { get; set; }

	public string? ProtectedGitHubToken { get; set; }

	public string? ProtectedWebhook { get; set; }

	public string? ProtectedAiKey { get; set; }

	public bool AiUseLocalKey { get; set; }

	public string? AiEndpointOverride { get; set; }
}
