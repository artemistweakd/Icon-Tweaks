using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IconTweaks.Core;

public sealed class RemotePermissions
{
	public Dictionary<string, string> Pages { get; set; } = new Dictionary<string, string>();

	/// <summary>Tweaks moved to another plan: tweak ID to plan.</summary>
	public Dictionary<string, string> Tweaks { get; set; } = new Dictionary<string, string>();

	/// <summary>Tweaks nobody can turn on for now. Turning them off and undo still work.</summary>
	public List<string> Off { get; set; } = new List<string>();

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Other { get; set; }
}
