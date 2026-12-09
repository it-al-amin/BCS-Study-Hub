using System.Text;
using BCSStudyHub.Application.Admin;
using BCSStudyHub.Application.ContentSources;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.ContentSources;
using BCSStudyHub.Infrastructure.Crawling;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Api.Tests;

/// <summary>Verification gate: a source is enabled and scheduled only after a person verified it and robots.txt permits crawling.</summary>
public sealed class SourceVerificationTests : IDisposable
{
    private sealed class RobotsFetcher : ISafeHttpFetcher
    {
        public string? RobotsBody { get; set; }
        public int? FailWithStatus { get; set; }
        public List<string[]?> Accepted { get; } = [];

        public Task<FetchResult> FetchAsync(Uri uri, FetchOptions? options, CancellationToken cancellationToken)
        {
            Accepted.Add(options?.AcceptedContentTypes);
            if (uri.AbsolutePath == "/robots.txt")
            {
                if (FailWithStatus is { } status)
                {
                    throw new FetchException("robots failed", status);
                }

                return Task.FromResult(new FetchResult(uri, "text/plain", Encoding.UTF8.GetBytes(RobotsBody ?? string.Empty), null, null, false));
            }

            throw new FetchException("not found", 404);
        }

        public void SetMinimumInterval(string host, TimeSpan interval)
        {
        }
    }

    private readonly ApplicationDbContext dbContext = new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 12, 9, 6, 0, 0, TimeSpan.Zero));
    private readonly RobotsFetcher fetcher = new() { RobotsBody = "User-agent: *\nDisallow: /private" };
    private readonly ContentSourceService sources;
    private readonly SourceVerificationService verification;
    private readonly Guid actor = Guid.NewGuid();

    public SourceVerificationTests()
    {
        var robots = new RobotsService(fetcher, Options.Create(new CrawlerOptions()), clock);
        sources = new ContentSourceService(dbContext, new HttpContextAccessor(), clock);
        verification = new SourceVerificationService(dbContext, new HttpContextAccessor(), clock, robots);
    }

    private static ContentSourceInput Input(string url = "https://example.org/") =>
        new() { Name = "Example", BaseUrl = url, Category = "Official" };

    private static ContentSourceVerificationRequest Verify(string note = "Terms and API policy read; reuse of titles and links allowed.") =>
        new() { Status = "Verified", Note = note };

    private async Task<ContentSourceDto> VerifiedAsync(ContentSourceInput? input = null)
    {
        var created = await sources.CreateAsync(input ?? Input(), actor, default);
        await verification.CheckRobotsAsync(created.Id, actor, default);
        return await verification.SetVerificationAsync(created.Id, Verify(), actor, default);
    }

    [Fact]
    public async Task ASourceCannotBeEnabledUntilAPersonVerifiesIt()
    {
        var created = await sources.CreateAsync(Input(), actor, default);
        Assert.Equal("Unverified", created.VerificationStatus);
        Assert.Equal("Unchecked", created.RobotsPolicy);
        Assert.False(created.CanBeEnabled);
        Assert.NotNull(created.EnableBlockedReason);

        var blocked = await Assert.ThrowsAsync<AdminException>(() => sources.SetEnabledAsync(created.Id, true, actor, default));
        Assert.Equal(StatusCodes.Status409Conflict, blocked.StatusCode);

        // A note is mandatory, and the robots finding must permit crawling, before a source can be verified.
        await Assert.ThrowsAsync<AdminException>(() => verification.SetVerificationAsync(created.Id, new() { Status = "Verified" }, actor, default));
        var robotsMissing = await Assert.ThrowsAsync<AdminException>(() => verification.SetVerificationAsync(created.Id, Verify(), actor, default));
        Assert.Contains("robots check", robotsMissing.Message, StringComparison.OrdinalIgnoreCase);

        await verification.CheckRobotsAsync(created.Id, actor, default);
        var verified = await verification.SetVerificationAsync(created.Id, Verify(), actor, default);
        Assert.Equal("Verified", verified.VerificationStatus);
        Assert.Equal(clock.Now, verified.LastVerifiedAt);
        Assert.Equal(actor, verified.VerifiedById);
        Assert.Equal(clock.Now.AddDays(365), verified.VerificationExpiresAt);
        Assert.True(verified.CanBeEnabled);
        Assert.Contains("Verified", (await dbContext.ContentSources.SingleAsync()).Notes);

        Assert.True((await sources.SetEnabledAsync(created.Id, true, actor, default)).IsEnabled);
    }

    [Fact]
    public async Task AVerificationOlderThanAYearNoLongerCounts()
    {
        var source = await VerifiedAsync();
        clock.Now = clock.Now.AddDays(366);

        var current = await sources.GetAsync(source.Id, default);
        Assert.False(current.CanBeEnabled);
        Assert.Contains("year", current.EnableBlockedReason);
        await Assert.ThrowsAsync<AdminException>(() => sources.SetEnabledAsync(source.Id, true, actor, default));
    }

    [Theory]
    [InlineData("User-agent: *\nDisallow: /", "Restricted")]
    [InlineData("User-agent: *\nDisallow: /private\nCrawl-delay: 10", "Allowed")]
    public async Task RobotsCheckRecordsWhatTheSiteAllows(string robots, string expected)
    {
        fetcher.RobotsBody = robots;
        var source = await sources.CreateAsync(Input(), actor, default);
        var result = await verification.CheckRobotsAsync(source.Id, actor, default);

        Assert.Equal(expected, result.RobotsPolicy);
        Assert.Equal(expected == "Allowed" ? 10 : null, result.CrawlDelaySeconds);
        var stored = await dbContext.ContentSources.SingleAsync();
        Assert.Equal(Enum.Parse<RobotsPolicy>(expected), stored.RobotsPolicy);
        Assert.Equal(clock.Now, stored.RobotsCheckedAt);
    }

    [Theory]
    [InlineData(404, "Absent")]
    [InlineData(503, "Unreachable")]
    [InlineData(429, "Unreachable")]
    public async Task RobotsCheckTellsMissingFilesFromUnreadableOnes(int status, string expected)
    {
        fetcher.FailWithStatus = status;
        var source = await sources.CreateAsync(Input(), actor, default);
        Assert.Equal(expected, (await verification.CheckRobotsAsync(source.Id, actor, default)).RobotsPolicy);
    }

    [Fact]
    public async Task ARestrictiveRobotsFindingBlocksVerificationAndSwitchesAnEnabledSourceOff()
    {
        var source = await VerifiedAsync();
        await sources.SetEnabledAsync(source.Id, true, actor, default);

        fetcher.RobotsBody = "User-agent: *\nDisallow: /";
        await verification.CheckRobotsAsync(source.Id, actor, default);

        var stored = await sources.GetAsync(source.Id, default);
        Assert.False(stored.IsEnabled);
        Assert.False(stored.CanBeEnabled);
        Assert.Equal("Restricted", stored.RobotsPolicy);
        await Assert.ThrowsAsync<AdminException>(() => verification.SetVerificationAsync(source.Id, Verify(), actor, default));
    }

    [Fact]
    public async Task MarkingASourceRestrictedOrUnverifiedSwitchesItOff()
    {
        var source = await VerifiedAsync();
        await sources.SetEnabledAsync(source.Id, true, actor, default);

        var restricted = await verification.SetVerificationAsync(
            source.Id, new() { Status = "Restricted", Note = "Terms forbid automated access." }, actor, default);
        Assert.False(restricted.IsEnabled);
        Assert.Equal("Restricted", restricted.VerificationStatus);
        Assert.Contains("restricted", restricted.EnableBlockedReason);
        await Assert.ThrowsAsync<AdminException>(() => sources.SetEnabledAsync(source.Id, true, actor, default));
    }

    [Fact]
    public async Task EditingWhatWasReviewedResetsTheVerificationButOtherEditsKeepIt()
    {
        var source = await VerifiedAsync();
        await sources.SetEnabledAsync(source.Id, true, actor, default);

        var harmless = await sources.UpdateAsync(source.Id, Input() with { Priority = 5, Notes = "tuned" }, actor, default);
        Assert.Equal("Verified", harmless.VerificationStatus);
        Assert.True(harmless.IsEnabled);

        var moreRetained = await sources.UpdateAsync(source.Id, Input() with { RetentionPolicy = "ExcerptAndSummary" }, actor, default);
        Assert.Equal("Unverified", moreRetained.VerificationStatus);
        Assert.False(moreRetained.IsEnabled);
        Assert.Equal("Unchecked", moreRetained.RobotsPolicy);
        Assert.Null(moreRetained.LastVerifiedAt);

        // Keeping less than before never needs a new review, and a moved URL always does.
        var second = await VerifiedAsync(Input("https://second.example.org/"));
        var narrower = await sources.UpdateAsync(second.Id, Input("https://second.example.org/") with { RetentionPolicy = "LinkAndMetadataOnly" }, actor, default);
        Assert.Equal("Verified", narrower.VerificationStatus);
        var moved = await sources.UpdateAsync(second.Id, Input("https://moved.example.org/"), actor, default);
        Assert.Equal("Unverified", moved.VerificationStatus);
    }

    [Fact]
    public async Task AllowedContentTypesAreNormalisedAndValidated()
    {
        var created = await sources.CreateAsync(Input() with { AllowedContentTypes = " Text/HTML , application/xml,text/html" }, actor, default);
        Assert.Equal("text/html,application/xml", created.AllowedContentTypes);

        await Assert.ThrowsAsync<AdminException>(() => sources.CreateAsync(Input("https://other.example.org/") with { AllowedContentTypes = "image/png" }, actor, default));
        Assert.Null((await sources.CreateAsync(Input("https://blank.example.org/") with { AllowedContentTypes = "  " }, actor, default)).AllowedContentTypes);
    }

    [Fact]
    public async Task AllowedContentTypesOnlyNarrowWhatTheScannerAccepts()
    {
        var processor = new ContentScanProcessor(
            dbContext, fetcher, new RobotsService(fetcher, Options.Create(new CrawlerOptions()), clock),
            Options.Create(new CrawlerOptions()), clock, NullLogger<ContentScanProcessor>.Instance);

        async Task<ContentSourceScan> RunAsync(string? allowed)
        {
            var source = new ContentSource
            {
                Id = Guid.NewGuid(), Name = "Feed", BaseUrl = $"https://{Guid.NewGuid():N}.example.org/", ExtractionMethod = ContentExtractionMethod.Feed,
                FeedUrl = "https://example.org/feed.xml", AllowedContentTypes = allowed,
            };
            var scan = new ContentSourceScan { Id = Guid.NewGuid(), Source = source, Status = ContentScanStatus.Running, RequestedAt = clock.Now };
            dbContext.Add(scan);
            await dbContext.SaveChangesAsync();
            fetcher.Accepted.Clear();
            await processor.ProcessAsync(scan.Id, default);
            return await dbContext.ContentSourceScans.AsNoTracking().SingleAsync(row => row.Id == scan.Id);
        }

        // Narrowing: only the listed type is requested for the feed (the robots.txt request is separate).
        await RunAsync("application/rss+xml");
        Assert.Contains(fetcher.Accepted, types => types is { Length: 1 } && types[0] == "application/rss+xml");

        // A list with nothing the method can read fails the scan clearly, without fetching the feed.
        var failed = await RunAsync("text/html");
        Assert.Equal(ContentScanStatus.Failed, failed.Status);
        Assert.Contains("allowed content types", failed.ErrorMessage);
        Assert.DoesNotContain(fetcher.Accepted, types => types is not null && types.Contains("application/rss+xml"));

        // Unset means the method's defaults.
        await RunAsync(null);
        Assert.Contains(fetcher.Accepted, types => types is { Length: > 1 } && types.Contains("application/rss+xml") && types.Contains("application/xml"));
    }

    [Fact]
    public async Task TwoScansCannotBothClaimTheSameQueuedScan()
    {
        var store = Guid.NewGuid().ToString();
        ApplicationDbContext Open() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(store).Options);
        var scanId = Guid.NewGuid();
        await using (var seed = Open())
        {
            seed.ContentSourceScans.Add(new ContentSourceScan
            {
                Id = scanId, Source = new ContentSource { Id = Guid.NewGuid(), Name = "S", BaseUrl = "https://s.example.org/" },
                Status = ContentScanStatus.Queued, RequestedAt = clock.Now,
            });
            await seed.SaveChangesAsync();
        }

        await using var first = Open();
        await using var second = Open();
        var scanA = await first.ContentSourceScans.SingleAsync(scan => scan.Id == scanId);
        var scanB = await second.ContentSourceScans.SingleAsync(scan => scan.Id == scanId);
        scanA.Status = ContentScanStatus.Running;
        scanB.Status = ContentScanStatus.Running;

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    public void Dispose() => dbContext.Dispose();
}
