using BCSStudyHub.Application.ContentSources;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Crawling;
using BCSStudyHub.Infrastructure.Persistence;
using BCSStudyHub.Infrastructure.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BCSStudyHub.Api.Tests;

/// <summary>Which sources the daily job queues, and the guarantee that seeded sources never start enabled.</summary>
public sealed class SourceMonitoringPlanTests : IDisposable
{
    private readonly ApplicationDbContext dbContext = new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 12, 8, 18, 5, 0, TimeSpan.Zero));
    private readonly SourceScanPlanner planner;

    public SourceMonitoringPlanTests() =>
        planner = new SourceScanPlanner(dbContext, clock, NullLogger<SourceScanPlanner>.Instance);

    private ContentSource Source(string name, Action<ContentSource>? tweak = null)
    {
        var source = new ContentSource
        {
            Id = Guid.NewGuid(), Name = name, BaseUrl = $"https://{name.ToLowerInvariant().Replace(' ', '-')}.example.org/",
            ExtractionMethod = ContentExtractionMethod.Feed, FeedUrl = "https://example.org/feed.xml", IsEnabled = true,
            VerificationStatus = ContentSourceVerificationStatus.Verified, LastVerifiedAt = clock.Now.AddDays(-30),
            RobotsPolicy = RobotsPolicy.Allowed, ScanIntervalMinutes = 1440,
        };
        tweak?.Invoke(source);
        dbContext.ContentSources.Add(source);
        return source;
    }

    [Fact]
    public async Task QueuesOnlyEnabledVerifiedSourcesThatAreDue()
    {
        var due = Source("Due");
        var neverScanned = Source("Never scanned");
        Source("Scanned yesterday", source => source.LastScanAt = clock.Now.AddHours(-23).AddMinutes(-50)); // Daily drift is tolerated.
        Source("Disabled", source => source.IsEnabled = false);
        Source("Archived", source => source.Status = ContentSourceStatus.Archived);
        Source("Legacy enabled but unverified", source => source.VerificationStatus = ContentSourceVerificationStatus.Unverified);
        Source("Review expired", source => source.LastVerifiedAt = clock.Now.AddDays(-400));
        Source("Restricted site", source => source.VerificationStatus = ContentSourceVerificationStatus.Restricted);
        Source("Robots blocks", source => source.RobotsPolicy = RobotsPolicy.Restricted);
        Source("Robots unreadable", source => source.RobotsPolicy = RobotsPolicy.Unreachable);
        Source("Manual only", source => source.ExtractionMethod = ContentExtractionMethod.ManualOnly);
        Source("Scanned an hour ago", source => source.LastScanAt = clock.Now.AddHours(-1));
        var busy = Source("Already queued");
        dbContext.ContentSourceScans.Add(new ContentSourceScan { Id = Guid.NewGuid(), SourceId = busy.Id, Status = ContentScanStatus.Running, RequestedAt = clock.Now });
        await dbContext.SaveChangesAsync();

        var plan = await planner.EnqueueDueScansAsync(default);

        Assert.Equal(3, plan.Queued); // "Due", "Never scanned" and the daily source scanned just under 24 hours ago
        var queued = await dbContext.ContentSourceScans.AsNoTracking()
            .Where(scan => scan.Status == ContentScanStatus.Queued).ToListAsync();
        Assert.Equal(3, queued.Count);
        Assert.All(queued, scan =>
        {
            Assert.Equal(ContentScanTrigger.Scheduled, scan.Trigger);
            Assert.Equal(clock.Now, scan.RequestedAt);
            Assert.Null(scan.RequestedById);
        });
        Assert.Contains(queued, scan => scan.SourceId == due.Id);
        Assert.Contains(queued, scan => scan.SourceId == neverScanned.Id);
        Assert.Equal((3, 2, 1, 1, 1), (plan.NotVerified, plan.RobotsBlocked, plan.ManualOnly, plan.AlreadyQueued, plan.NotDue));
    }

    [Fact]
    public async Task RunningTheJobTwiceDoesNotQueueDuplicates()
    {
        Source("Only");
        await dbContext.SaveChangesAsync();
        var job = new SourceMonitoringJob(planner);

        var first = await job.ExecuteAsync(new ScheduledJobContext(new DateOnly(2026, 12, 9), 1, clock.Now), default);
        var second = await job.ExecuteAsync(new ScheduledJobContext(new DateOnly(2026, 12, 9), 2, clock.Now), default);

        Assert.Equal(1, first.Processed);
        Assert.Equal((0, 1), (second.Processed, second.Skipped));
        Assert.Equal(1, await dbContext.ContentSourceScans.CountAsync());
        Assert.Contains("already queued 1", second.Summary);
    }

    public void Dispose() => dbContext.Dispose();
}

public sealed class ContentSourceSeedingTests : IDisposable
{
    // The sources requested for monitoring, written out independently of the seeder so a typo in either shows up here.
    private static readonly string[] RequestedUrls =
    [
        "https://bpsc.gov.bd/", "https://bangladesh.gov.bd/", "https://bbs.gov.bd/", "https://www.bb.org.bd/", "https://mof.gov.bd/",
        "https://www.parliament.gov.bd/", "https://mofa.gov.bd/", "https://plancomm.gov.bd/", "https://nctb.gov.bd/", "https://modmr.gov.bd/",
        "https://bdlaws.minlaw.gov.bd/",
        "https://www.prothomalo.com/", "https://www.thedailystar.net/", "https://bdnews24.com/", "https://www.dhakatribune.com/",
        "https://www.un.org/", "https://www.worldbank.org/", "https://www.imf.org/", "https://www.wto.org/", "https://www.who.int/",
        "https://www.unesco.org/", "https://www.ipcc.ch/", "https://www.sipri.org/",
        "https://bd3schools.com/", "https://www.xam.bd/", "https://bijoyi.com/en/",
        "https://www.bdgovernmentjobs.com/en/resources/free-resources/",
    ];

    private readonly ApplicationDbContext dbContext = new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private ContentSourceSeeder Seeder() => new(dbContext, NullLogger<ContentSourceSeeder>.Instance);

    [Fact]
    public async Task EverySeededSourceStartsDisabledAndUnverified()
    {
        await Seeder().SeedAsync();
        var all = await dbContext.ContentSources.AsNoTracking().ToListAsync();

        Assert.All(all, source =>
        {
            Assert.False(source.IsEnabled);
            Assert.Equal(ContentSourceVerificationStatus.Unverified, source.VerificationStatus);
            Assert.Null(source.LastVerifiedAt);
            Assert.NotEqual(RobotsPolicy.Unchecked, source.RobotsPolicy);
            Assert.NotNull(source.RobotsCheckedAt);
        });
        foreach (var url in RequestedUrls)
        {
            Assert.Contains(all, source => source.BaseUrl == url);
        }
    }

    [Fact]
    public async Task RequestedSourcesKeepOnlyLinksAndMetadataAndUseASitemapWhenOneIsConfirmed()
    {
        await Seeder().SeedAsync();
        var requested = await dbContext.ContentSources.AsNoTracking().Where(source => RequestedUrls.Contains(source.BaseUrl)).ToListAsync();

        Assert.Equal(RequestedUrls.Length, requested.Count);
        Assert.All(requested, source =>
        {
            Assert.Equal(ContentRetentionPolicy.LinkAndMetadataOnly, source.RetentionPolicy);
            Assert.Null(SourceUrlRules.Validate(source.BaseUrl, true, "BaseUrl"));
            if (source.SitemapUrl is not null)
            {
                Assert.Equal(ContentExtractionMethod.Sitemap, source.ExtractionMethod);
                Assert.Null(SourceUrlRules.Validate(source.SitemapUrl, false, "SitemapUrl"));
                // The crawler only follows a sitemap on the source's own host.
                Assert.Equal(new Uri(source.BaseUrl).IdnHost, new Uri(source.SitemapUrl).IdnHost);
                Assert.All(SourceContentTypes.Parse(source.AllowedContentTypes), type => Assert.Contains(type, SourceContentTypes.Known));
            }
            else
            {
                Assert.Equal(ContentExtractionMethod.ManualOnly, source.ExtractionMethod);
            }
        });
    }

    [Fact]
    public async Task SourcesThatBlockAiCrawlersCarryARightsNoteAndTheTermsReviewIsMarkedPending()
    {
        await Seeder().SeedAsync();
        foreach (var url in new[] { "https://bdnews24.com/", "https://www.unesco.org/" })
        {
            var source = await dbContext.ContentSources.AsNoTracking().SingleAsync(row => row.BaseUrl == url);
            Assert.Contains("AI", source.RightsNote);
        }

        var notes = await dbContext.ContentSources.AsNoTracking().Where(source => RequestedUrls.Contains(source.BaseUrl)).Select(source => source.Notes).ToListAsync();
        Assert.All(notes, note => Assert.Contains("NOT been reviewed", note));
    }

    [Fact]
    public async Task SeedingIsIdempotentAndNeverTouchesAnAdministratorsChanges()
    {
        await Seeder().SeedAsync();
        var count = await dbContext.ContentSources.CountAsync();

        var edited = await dbContext.ContentSources.FirstAsync(source => source.BaseUrl == "https://bpsc.gov.bd/");
        edited.IsEnabled = true;
        edited.VerificationStatus = ContentSourceVerificationStatus.Verified;
        edited.Priority = 77;
        await dbContext.SaveChangesAsync();

        await Seeder().SeedAsync();

        Assert.Equal(count, await dbContext.ContentSources.CountAsync());
        var after = await dbContext.ContentSources.AsNoTracking().SingleAsync(source => source.BaseUrl == "https://bpsc.gov.bd/");
        Assert.True(after.IsEnabled);
        Assert.Equal((ContentSourceVerificationStatus.Verified, 77), (after.VerificationStatus, after.Priority));
    }

    public void Dispose() => dbContext.Dispose();
}
