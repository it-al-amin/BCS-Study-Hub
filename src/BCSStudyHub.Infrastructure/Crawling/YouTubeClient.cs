using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;

namespace BCSStudyHub.Infrastructure.Crawling;

internal sealed record YouTubeVideo(string VideoId, string Title, string? Summary, DateTimeOffset? PublishedAt, string? Language);

internal interface IYouTubeClient
{
    Task<IReadOnlyList<YouTubeVideo>> GetRecentUploadsAsync(string channelId, int max, CancellationToken cancellationToken);
}

internal static partial class YouTubeChannel
{
    public static bool IsYouTube(string baseUrl) =>
        Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
        && (uri.IdnHost.Equals("www.youtube.com", StringComparison.OrdinalIgnoreCase) || uri.IdnHost.Equals("youtube.com", StringComparison.OrdinalIgnoreCase));

    /// <summary>Accepts only https://www.youtube.com/channel/UC... ids; anything else (handles, videos, playlists) is not a channel we can list.</summary>
    public static string? ParseChannelId(string baseUrl)
    {
        if (!IsYouTube(baseUrl))
        {
            return null;
        }

        var match = ChannelPath().Match(new Uri(baseUrl).AbsolutePath);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex(@"^/channel/(UC[A-Za-z0-9_-]{22})/?$")]
    private static partial Regex ChannelPath();
}

/// <summary>
/// YouTube Data API v3 (official API, no scraping). Cost per scan: playlistItems.list (1 unit) + videos.list (1 unit), against the
/// default 10,000 units/day. The key is read only from the YOUTUBE_API_KEY environment variable and sent in a header, so it never
/// appears in a URL, log line or error message. Only video ids, titles, short descriptions, channel name and dates are kept.
/// </summary>
internal sealed partial class YouTubeApiClient(HttpClient http) : IYouTubeClient
{
    private const int MinimumSeconds = 60; // skips Shorts and trailers

    public async Task<IReadOnlyList<YouTubeVideo>> GetRecentUploadsAsync(string channelId, int max, CancellationToken cancellationToken)
    {
        var key = Environment.GetEnvironmentVariable("YOUTUBE_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new FetchException("YouTube discovery needs the YOUTUBE_API_KEY environment variable on the server.");
        }

        // A channel's uploads playlist id is its channel id with the "UC" prefix replaced by "UU".
        var uploads = "UU" + channelId[2..];
        using var list = await GetAsync($"playlistItems?part=contentDetails&maxResults={Math.Clamp(max, 1, 50)}&playlistId={uploads}", key, cancellationToken);
        var ids = new List<string>();
        foreach (var item in list.RootElement.GetProperty("items").EnumerateArray())
        {
            if (item.TryGetProperty("contentDetails", out var details) && details.TryGetProperty("videoId", out var id) && id.GetString() is { Length: > 0 } videoId
                && VideoIdPattern().IsMatch(videoId))
            {
                ids.Add(videoId);
            }
        }

        if (ids.Count == 0)
        {
            return [];
        }

        using var detail = await GetAsync($"videos?part=snippet,contentDetails,status&maxResults=50&id={string.Join(',', ids)}", key, cancellationToken);
        var videos = new List<YouTubeVideo>();
        foreach (var item in detail.RootElement.GetProperty("items").EnumerateArray())
        {
            var video = ToVideo(item);
            if (video is not null)
            {
                videos.Add(video);
            }
        }

        // Keep the playlist's newest-first order.
        return videos.OrderBy(video => ids.IndexOf(video.VideoId)).ToList();
    }

    internal static YouTubeVideo? ToVideo(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idElement) || idElement.GetString() is not { } id || !VideoIdPattern().IsMatch(id)
            || !item.TryGetProperty("snippet", out var snippet) || !item.TryGetProperty("status", out var status))
        {
            return null;
        }

        // Public, embeddable, finished videos only: no private/unlisted, no live or upcoming streams, no Shorts.
        if (Text(status, "privacyStatus") != "public" || !(status.TryGetProperty("embeddable", out var embeddable) && embeddable.ValueKind == JsonValueKind.True)
            || (Text(snippet, "liveBroadcastContent") is { } live && live != "none"))
        {
            return null;
        }

        var seconds = 0;
        if (item.TryGetProperty("contentDetails", out var content) && Text(content, "duration") is { } duration)
        {
            try
            {
                seconds = (int)XmlConvert.ToTimeSpan(duration).TotalSeconds;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        var title = Text(snippet, "title");
        if (seconds < MinimumSeconds || string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var description = (Text(snippet, "description") ?? string.Empty).Trim();
        if (description.Length > 300)
        {
            description = description[..300];
        }

        var summary = $"Channel: {Text(snippet, "channelTitle")} | Duration: {seconds / 60}:{seconds % 60:00}" + (description.Length > 0 ? $" | {description}" : string.Empty);
        var language = (Text(snippet, "defaultAudioLanguage") ?? Text(snippet, "defaultLanguage"))?.Split('-')[0].ToLowerInvariant();
        DateTimeOffset? published = DateTimeOffset.TryParse(Text(snippet, "publishedAt"), out var parsed) ? parsed : null;
        return new YouTubeVideo(id, title.Trim(), summary, published, language is { Length: 2 } ? language : null);
    }

    private async Task<JsonDocument> GetAsync(string relativeUrl, string key, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        request.Headers.Add("x-goog-api-key", key);
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new FetchException("The YouTube API could not be reached.", transient: true);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FetchException("The YouTube API timed out.", transient: true);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // Only the status and Google's short reason code are used; the body is never copied into a message.
                var reason = await ReadReasonAsync(response, cancellationToken);
                throw new FetchException(reason == "quotaExceeded" || reason == "rateLimitExceeded"
                    ? "The YouTube API daily quota is used up; the scan will work again after it resets."
                    : (int)response.StatusCode switch
                    {
                        404 => "The YouTube channel was not found or has no uploads.",
                        400 => "The YouTube API rejected the request (check the channel id).",
                        401 or 403 => "The YouTube API refused the key (check that YouTube Data API v3 is enabled for it).",
                        _ => $"The YouTube API returned HTTP {(int)response.StatusCode}.",
                    }, (int)response.StatusCode, transient: reason is "quotaExceeded" or "rateLimitExceeded" || (int)response.StatusCode >= 500);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length > 2_000_000)
            {
                throw new FetchException("The YouTube API response was unexpectedly large.");
            }

            try
            {
                return JsonDocument.Parse(bytes);
            }
            catch (JsonException)
            {
                throw new FetchException("The YouTube API returned an unreadable response.");
            }
        }
    }

    private static async Task<string?> ReadReasonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(cancellationToken));
            return document.RootElement.GetProperty("error").GetProperty("errors")[0].GetProperty("reason").GetString();
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdPattern();
}
