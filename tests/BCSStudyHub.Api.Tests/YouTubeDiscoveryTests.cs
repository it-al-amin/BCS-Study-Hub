using System.Net;
using System.Text;
using System.Text.Json;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Crawling;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Api.Tests;

/// <summary>All tests here share the YOUTUBE_API_KEY environment variable, so they live in one class and run one after another.</summary>
public sealed class YouTubeDiscoveryTests : IDisposable
{
    private const string Channel = "UCabcdefghijklmnopqrstuv"; // UC + 22 characters
    private const string SecretKey = "test-key-should-never-leak";
    private readonly string? previousKey = Environment.GetEnvironmentVariable("YOUTUBE_API_KEY");

    public YouTubeDiscoveryTests() => Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", SecretKey);

    public void Dispose() => Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", previousKey);

    [Theory]
    [InlineData("https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv", true)]
    [InlineData("https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv/", true)]
    [InlineData("https://www.youtube.com/@somehandle", false)]
    [InlineData("https://www.youtube.com/watch?v=abcdefghijk", false)]
    [InlineData("https://www.youtube.com/channel/UCshort", false)]
    [InlineData("https://example.com/channel/UCabcdefghijklmnopqrstuv", false)]
    public void Only_real_channel_urls_are_accepted(string url, bool ok) =>
        Assert.Equal(ok, YouTubeChannel.ParseChannelId(url) is not null);

    private static object Video(string id, string duration = "PT10M5S", string privacy = "public", bool embeddable = true, string live = "none", string title = "Budget explained") => new
    {
        id,
        snippet = new { title, description = "All about the budget.", channelTitle = "BCS Channel", publishedAt = "2026-12-01T10:00:00Z", defaultAudioLanguage = "bn-BD", liveBroadcastContent = live },
        contentDetails = new { duration },
        status = new { privacyStatus = privacy, embeddable },
    };

    private static string Playlist(params string[] ids) =>
        "{\"items\":[" + string.Join(",", ids.Select(id => $"{{\"contentDetails\":{{\"videoId\":\"{id}\"}}}}")) + "]}";

    private sealed class Stub(Func<HttpRequestMessage, (HttpStatusCode, string)> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var (status, body) = respond(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private static YouTubeApiClient Client(Stub stub) => new(new HttpClient(stub) { BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/") });

    [Fact]
    public async Task Lists_uploads_with_the_key_in_a_header_never_the_url_and_keeps_only_suitable_videos()
    {
        var stub = new Stub(request => request.RequestUri!.AbsolutePath.EndsWith("playlistItems")
            ? (HttpStatusCode.OK, Playlist("aaaaaaaaaaa", "bbbbbbbbbbb", "ccccccccccc", "ddddddddddd", "eeeeeeeeeee", "fffffffffff"))
            : (HttpStatusCode.OK, JsonSerializer.Serialize(new
            {
                items = new[]
                {
                    Video("fffffffffff"), Video("aaaaaaaaaaa", duration: "PT30S"), Video("bbbbbbbbbbb", privacy: "unlisted"), Video("ccccccccccc", embeddable: false),
                    Video("ddddddddddd", live: "upcoming"), Video("eeeeeeeeeee", duration: "PT1H2M3S", title: "Second"),
                },
            })));

        var videos = await Client(stub).GetRecentUploadsAsync(Channel, 50, default);

        Assert.Equal(["eeeeeeeeeee", "fffffffffff"], videos.Select(v => v.VideoId).Order().ToArray());
        Assert.Equal("bn", videos.First(v => v.VideoId == "fffffffffff").Language);
        Assert.Contains("Duration: 10:05", videos.First(v => v.VideoId == "fffffffffff").Summary);
        Assert.Contains("Duration: 62:03", videos.First(v => v.VideoId == "eeeeeeeeeee").Summary);
        Assert.All(stub.Requests, request =>
        {
            Assert.DoesNotContain(SecretKey, request.RequestUri!.ToString());
            Assert.Equal(SecretKey, Assert.Single(request.Headers.GetValues("x-goog-api-key")));
        });
        Assert.Contains($"playlistId=UU{Channel[2..]}", stub.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task Missing_key_is_reported_without_calling_the_api()
    {
        Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", null);
        var stub = new Stub(_ => (HttpStatusCode.OK, "{}"));
        var error = await Assert.ThrowsAsync<FetchException>(() => Client(stub).GetRecentUploadsAsync(Channel, 10, default));
        Assert.Contains("YOUTUBE_API_KEY", error.Message);
        Assert.Empty(stub.Requests);
    }

    [Theory]
    [InlineData(403, "quotaExceeded", "quota", true)]
    [InlineData(403, "forbidden", "refused the key", false)]
    [InlineData(404, "playlistNotFound", "not found", false)]
    [InlineData(500, "backendError", "HTTP 500", true)]
    public async Task Api_errors_become_short_messages_that_never_echo_the_body(int status, string reason, string expected, bool transient)
    {
        var stub = new Stub(_ => ((HttpStatusCode)status, $"{{\"error\":{{\"errors\":[{{\"reason\":\"{reason}\"}}],\"message\":\"{SecretKey} leaked?\"}}}}"));

        var error = await Assert.ThrowsAsync<FetchException>(() => Client(stub).GetRecentUploadsAsync(Channel, 10, default));

        Assert.Contains(expected, error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("leaked", error.Message);
        Assert.DoesNotContain(SecretKey, error.Message);
        Assert.Equal(transient, error.Transient);
    }

    [Fact]
    public async Task Garbage_responses_and_hostile_video_ids_are_ignored()
    {
        var stub = new Stub(request => request.RequestUri!.AbsolutePath.EndsWith("playlistItems")
            ? (HttpStatusCode.OK, Playlist("../../etc/passwd", "short"))
            : (HttpStatusCode.OK, "{\"items\":[]}"));
        Assert.Empty(await Client(stub).GetRecentUploadsAsync(Channel, 10, default));
        Assert.Single(stub.Requests); // no second call when there is no valid id

        var broken = new Stub(_ => (HttpStatusCode.OK, "<html>"));
        await Assert.ThrowsAsync<FetchException>(() => Client(broken).GetRecentUploadsAsync(Channel, 10, default));
    }

    // ---- scan integration ----

    private sealed class FakeYouTube(params YouTubeVideo[] videos) : IYouTubeClient
    {
        public string? RequestedChannel { get; private set; }

        public Task<IReadOnlyList<YouTubeVideo>> GetRecentUploadsAsync(string channelId, int max, CancellationToken cancellationToken)
        {
            RequestedChannel = channelId;
            return Task.FromResult<IReadOnlyList<YouTubeVideo>>(videos);
        }
    }

    private sealed class NoFetch : ISafeHttpFetcher
    {
        public Task<FetchResult> FetchAsync(Uri uri, FetchOptions? options, CancellationToken cancellationToken) => throw new InvalidOperationException("no website fetch expected");
        public void SetMinimumInterval(string host, TimeSpan interval) { }
    }

    private static async Task<(ApplicationDbContext Db, ContentSourceScan Scan, FakeYouTube Client)> RunScanAsync(string baseUrl, ContentRetentionPolicy retention)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var client = new FakeYouTube(new YouTubeVideo("aaaaaaaaaaa", "Budget explained", "Channel: BCS | Duration: 10:05 | About the budget", DateTimeOffset.UtcNow, "bn"));
        var options = Options.Create(new CrawlerOptions());
        var processor = new ContentScanProcessor(db, new NoFetch(), new RobotsService(new NoFetch(), options, TimeProvider.System), options, TimeProvider.System,
            NullLogger<ContentScanProcessor>.Instance, client);
        var source = new ContentSource
        {
            Id = Guid.NewGuid(), Name = "YouTube channel", BaseUrl = baseUrl, ExtractionMethod = ContentExtractionMethod.Api,
            SourceType = ContentSourceType.OfficialApi, RetentionPolicy = retention, Language = "bn", Category = "Video",
        };
        db.ContentSources.Add(source);
        var scan = new ContentSourceScan { Id = Guid.NewGuid(), SourceId = source.Id, Status = ContentScanStatus.Running, StartedAt = DateTimeOffset.UtcNow, RequestedAt = DateTimeOffset.UtcNow };
        db.ContentSourceScans.Add(scan);
        await db.SaveChangesAsync();
        await processor.ProcessAsync(scan.Id, default);
        return (db, await db.ContentSourceScans.AsNoTracking().SingleAsync(row => row.Id == scan.Id), client);
    }

    [Fact]
    public async Task Scan_records_videos_as_private_pending_review_links_with_no_full_text()
    {
        var (db, scan, client) = await RunScanAsync($"https://www.youtube.com/channel/{Channel}", ContentRetentionPolicy.ExcerptAndSummary);

        Assert.Equal(ContentScanStatus.Succeeded, scan.Status);
        Assert.Equal(Channel, client.RequestedChannel);
        var row = await db.DiscoveredContents.SingleAsync();
        Assert.Equal("https://www.youtube.com/watch?v=aaaaaaaaaaa", row.CanonicalUrl);
        Assert.Equal(DiscoveredContentKind.Video, row.Kind);
        Assert.Equal(ContentVisibility.Private, row.Visibility);
        Assert.Equal(DiscoveredContentStatus.PendingReview, row.Status);
        Assert.Null(row.TextContent);
        Assert.Contains("Duration: 10:05", row.Excerpt);
        Assert.Equal("bn", row.Language);
        db.Dispose();
    }

    [Fact]
    public async Task Link_and_metadata_only_sources_keep_no_description_excerpt()
    {
        var (db, _, _) = await RunScanAsync($"https://www.youtube.com/channel/{Channel}", ContentRetentionPolicy.LinkAndMetadataOnly);
        var row = await db.DiscoveredContents.SingleAsync();
        Assert.Null(row.Excerpt);
        Assert.Null(row.TextContent);
        db.Dispose();
    }

    [Fact]
    public async Task A_handle_url_fails_clearly_and_records_a_failed_scan()
    {
        var (db, scan, client) = await RunScanAsync("https://www.youtube.com/@somehandle", ContentRetentionPolicy.ExcerptAndSummary);
        Assert.Equal(ContentScanStatus.Failed, scan.Status);
        Assert.Contains("/channel/UC", scan.ErrorMessage);
        Assert.Null(client.RequestedChannel);
        db.Dispose();
    }
}
