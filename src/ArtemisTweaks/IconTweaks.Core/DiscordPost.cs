using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace IconTweaks.Core;

/// <summary>A message for a Discord channel, sent through that channel's webhook.</summary>
public sealed record DiscordPost(string Title, string Text, string Link, string LinkText, string Image, bool PingEveryone)
{
	public static bool IsWebhook(string url)
	{
		return Regex.IsMatch(url, "^https://(?:ptb\\.|canary\\.)?discord(?:app)?\\.com/api/webhooks/\\d{15,21}/[A-Za-z0-9_-]{20,}$");
	}

	private static bool IsLink(string url)
	{
		return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps;
	}

	public string? Problem()
	{
		if (Title.Length == 0 || Text.Length == 0)
		{
			return "Write a title and a message first.";
		}
		if (Title.Length > 256 || Text.Length > 3500)
		{
			return "Keep the title under 256 characters and the message under 3,500.";
		}
		if ((Link.Length > 0 && !IsLink(Link)) || (Image.Length > 0 && !IsLink(Image)))
		{
			return "Links must be full https:// addresses.";
		}
		return null;
	}

	public string ToJson(DateTime nowUtc)
	{
		Dictionary<string, object> embed = new Dictionary<string, object>
		{
			["title"] = Title,
			["description"] = Text + ((Link.Length > 0) ? ("\n\n**" + ((LinkText.Length > 0) ? LinkText : "Get it here") + "**\n" + Link) : ""),
			["color"] = 16777215,
			["footer"] = new { text = "Artemis Tweaks" },
			["timestamp"] = nowUtc.ToString("yyyy-MM-ddTHH:mm:ssZ")
		};
		if (Image.Length > 0)
		{
			embed["image"] = new { url = Image };
		}
		return JsonSerializer.Serialize(new
		{
			content = (PingEveryone ? "@everyone" : ""),
			embeds = new object[1] { embed },
			allowed_mentions = new { parse = (PingEveryone ? new string[1] { "everyone" } : Array.Empty<string>()) }
		});
	}

	public async Task SendAsync(string webhook, HttpMessageHandler? handler = null)
	{
		if (!IsWebhook(webhook))
		{
			throw new InvalidOperationException("That isn't a Discord webhook link.");
		}
		if (Problem() is string problem)
		{
			throw new InvalidOperationException(problem);
		}
		using HttpClient http = ((handler == null) ? new HttpClient() : new HttpClient(handler));
		http.Timeout = TimeSpan.FromSeconds(15.0);
		using StringContent body = new StringContent(ToJson(DateTime.UtcNow), Encoding.UTF8, "application/json");
		using HttpResponseMessage reply = await http.PostAsync(webhook, body);
		if (!reply.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(reply.StatusCode switch
			{
				HttpStatusCode.NotFound or HttpStatusCode.Unauthorized => "Discord says this webhook doesn't exist any more. Make a new one and paste its link.",
				HttpStatusCode.TooManyRequests => "Discord wants you to slow down. Wait a minute, then try again.",
				_ => $"Discord said {(int)reply.StatusCode}. Nothing was posted."
			});
		}
	}
}
