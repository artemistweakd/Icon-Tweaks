namespace IconTweaks.Core;

/// <summary>Access given to one Discord account from the owner panel, without a role. Until is the last day (yyyy-MM-dd), or empty for no end.</summary>
public sealed class RemoteGift
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Tier { get; set; } = "Premium";

	public string Until { get; set; } = "";
}
