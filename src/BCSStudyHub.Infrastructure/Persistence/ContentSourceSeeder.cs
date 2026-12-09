using BCSStudyHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BCSStudyHub.Infrastructure.Persistence;

/// <summary>
/// Seeds a starter list of BCS-related sources so nobody has to type each URL. Idempotent: a source whose base URL
/// already exists is never touched, so admin edits (and enabled/verified state) survive restarts.
/// Every seeded source starts DISABLED and UNVERIFIED: robots.txt findings below were measured on the dates noted, but
/// terms of use, API/RSS policy and licensing still need a person's review before the source can be enabled
/// (see CRAWLING_POLICY.md). Sources that restrict reuse are limited to links and metadata.
/// </summary>
public sealed class ContentSourceSeeder(ApplicationDbContext dbContext, ILogger<ContentSourceSeeder> logger)
{
    private sealed record Seed(
        string Name,
        string LocalizedName,
        string BaseUrl,
        ContentExtractionMethod Method,
        string Category,
        string Language,
        int Priority,
        int Reliability,
        string? Include,
        string? Exclude,
        string Notes,
        string? SitemapUrl = null,
        RobotsPolicy Robots = RobotsPolicy.Absent,
        bool Enabled = false);

    /// <summary>A source from the 2026-12 review list. Retention is always link and metadata only until a person widens it.</summary>
    private sealed record ReviewSeed(
        string Name,
        string? LocalizedName,
        string BaseUrl,
        string Category,
        string Language,
        int Priority,
        int Reliability,
        RobotsPolicy Robots,
        string RobotsFinding,
        string? SitemapUrl = null,
        string? RightsNote = null,
        string? Extra = null);

    private static readonly DateTimeOffset ExistingSeedsCheckedAt = new(2026, 11, 23, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ReviewListCheckedAt = new(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
    private const string TermsPending = "Terms of use, API/RSS policy and licence have NOT been reviewed by a person yet.";
    private const string AiCrawlersBlocked = "robots.txt blocks AI crawlers; do not use this source's content for AI processing.";

    private static readonly ReviewSeed[] ReviewSeeds =
    [
        // Official Bangladesh sources
        new("BPSC – Official website", "বাংলাদেশ সরকারি কর্ম কমিশন (বিপিএসসি)", "https://bpsc.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Bangladesh National Web Portal", "জাতীয় তথ্য বাতায়ন", "https://bangladesh.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Allowed, "robots.txt present with no disallow rules; no sitemap listed"),
        new("Bangladesh Bureau of Statistics", "বাংলাদেশ পরিসংখ্যান ব্যুরো", "https://bbs.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Bangladesh Bank", "বাংলাদেশ ব্যাংক", "https://www.bb.org.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "robots.txt URL returns a small HTML page, not a rules file"),
        new("Ministry of Finance", "অর্থ মন্ত্রণালয়", "https://mof.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Bangladesh Parliament", "জাতীয় সংসদ", "https://www.parliament.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Ministry of Foreign Affairs", "পররাষ্ট্র মন্ত্রণালয়", "https://mofa.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Planning Commission", "পরিকল্পনা কমিশন", "https://plancomm.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("NCTB (textbook board)", "জাতীয় শিক্ষাক্রম ও পাঠ্যপুস্তক বোর্ড", "https://nctb.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Ministry of Disaster Management and Relief", "দুর্যোগ ব্যবস্থাপনা ও ত্রাণ মন্ত্রণালয়", "https://modmr.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404)"),
        new("Bangladesh Laws (bdlaws)", "বাংলাদেশের আইন", "https://bdlaws.minlaw.gov.bd/", "Official", "mixed", 10, 5, RobotsPolicy.Allowed, "robots.txt present with no disallow rules; no sitemap listed"),

        // News: restricted reuse, so links and metadata only
        new("Prothom Alo", "প্রথম আলো", "https://www.prothomalo.com/", "News", "bn", 40, 4, RobotsPolicy.Allowed, "robots.txt present, 4 disallow rules for all crawlers; sitemap and news sitemap listed",
            "https://www.prothomalo.com/sitemap.xml", "Commercial news site: keep links, titles and dates only; do not republish articles."),
        new("The Daily Star", null, "https://www.thedailystar.net/", "News", "en", 40, 4, RobotsPolicy.Allowed, "robots.txt present, 35 disallow rules for all crawlers; sitemap and Google News sitemap listed",
            "https://www.thedailystar.net/sitemap.xml", "Commercial news site: keep links, titles and dates only; do not republish articles."),
        new("bdnews24", null, "https://bdnews24.com/", "News", "en", 40, 4, RobotsPolicy.Allowed, "robots.txt present, 1 disallow rule for all crawlers; three sitemaps listed; blocks the anthropic-ai and GPTBot crawlers",
            "https://bdnews24.com/sitemap.xml", "Commercial news site: keep links, titles and dates only. " + AiCrawlersBlocked),
        new("Dhaka Tribune", null, "https://www.dhakatribune.com/", "News", "en", 40, 4, RobotsPolicy.Allowed, "robots.txt present, 7 disallow rules for all crawlers; sitemap and news sitemap listed",
            "https://www.dhakatribune.com/sitemap.xml", "Commercial news site: keep links, titles and dates only; do not republish articles."),

        // International organisations
        new("United Nations", null, "https://www.un.org/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present, 37 disallow rules, Crawl-delay 10 seconds; no sitemap listed"),
        new("World Bank", null, "https://www.worldbank.org/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present with no disallow rules; sitemap listed",
            "https://www.worldbank.org/sitemap.xml"),
        new("International Monetary Fund", null, "https://www.imf.org/", "International", "en", 30, 5, RobotsPolicy.Absent, "no robots.txt (HTTP 404, JSON error body)"),
        new("World Trade Organization", null, "https://www.wto.org/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present, 10 disallow rules; sitemap listed",
            "https://www.wto.org/sitemap.xml"),
        new("World Health Organization", null, "https://www.who.int/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present with no disallow rules for all crawlers; blocks CCBot; sitemap index is listed over http:// only (the crawler needs https)",
            null, null, "Choose an extraction method once an https sitemap, feed or API is confirmed."),
        new("UNESCO", null, "https://www.unesco.org/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present, 1,634 disallow rules; Content-Signal search=yes, ai-input=yes, ai-train=no; blocks Bytespider, CCBot, ClaudeBot and GPTBot; sitemap listed",
            "https://www.unesco.org/unesco-sitemap.xml", "UNESCO declares ai-train=no. " + AiCrawlersBlocked),
        new("IPCC", null, "https://www.ipcc.ch/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present, 1 disallow rule; no sitemap listed"),
        new("SIPRI", null, "https://www.sipri.org/", "International", "en", 30, 5, RobotsPolicy.Allowed, "robots.txt present, 36 disallow rules, Crawl-delay 10 seconds; sitemap listed",
            "https://www.sipri.org/sitemap.xml"),

        // BCS preparation sites: commercial, links and metadata only
        new("bd3schools", null, "https://bd3schools.com/", "Education", "bn", 60, 2, RobotsPolicy.Allowed, "robots.txt present, 7 disallow rules; sitemap listed",
            "https://bd3schools.com/sitemap.xml", "Commercial preparation site: keep links and titles only; never copy its study material."),
        new("Xam.bd", null, "https://www.xam.bd/", "Education", "bn", 60, 2, RobotsPolicy.Allowed, "robots.txt present, 2 disallow rules; no sitemap listed",
            null, "Commercial preparation site: keep links and titles only; never copy its study material."),
        new("Bijoyi", null, "https://bijoyi.com/en/", "Education", "en", 60, 2, RobotsPolicy.Allowed, "robots.txt present, 5 disallow rules; sitemap listed",
            "https://bijoyi.com/sitemap.xml", "Commercial preparation site: keep links and titles only; never copy its study material."),
        new("BD Government Jobs – free resources", null, "https://www.bdgovernmentjobs.com/en/resources/free-resources/", "Education", "en", 60, 2, RobotsPolicy.Allowed,
            "robots.txt present with no disallow rules; its sitemap is on a different host name (no www), which the crawler does not follow",
            null, "Commercial preparation site: keep links and titles only; never copy its study material."),
    ];

    private const string PortalNote =
        "Public government notices. robots.txt absent on 2026-11-23, so crawling is not restricted; the bot still limits itself to one request per second.";

    private static readonly string[] BpscExclude = ["/pages/officers", "/pages/photo-galleries", "/pages/biographies", "/pages/committees"];

    private static readonly Seed[] Seeds =
    [
        new("BPSC – Notices", "বিপিএসসি – নোটিশ", "https://bpsc.gov.bd/pages/notices", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 1, 5,
            "/pages/notices/", null, "Bangladesh Public Service Commission notices. " + PortalNote),
        new("BPSC – Circulars", "বিপিএসসি – বিজ্ঞপ্তি", "https://bpsc.gov.bd/pages/notification-circulars", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 1, 5,
            "/pages/notification-circulars/", null, "Official BPSC circulars. " + PortalNote),
        new("BPSC – Exams and results", "বিপিএসসি – পরীক্ষা ও ফলাফল", "https://bpsc.gov.bd/pages/psc-exams", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 1, 5,
            "/pages/psc-exams/", null, "Exam schedules, syllabus pages and results. " + PortalNote),
        new("BPSC – Publications", "বিপিএসসি – প্রকাশনা", "https://bpsc.gov.bd/pages/publications", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 2, 5,
            "/pages/publications/", null, "Bulletins, training manuals and annual reports. " + PortalNote),
        new("Public Administration Ministry – Notices", "জনপ্রশাসন মন্ত্রণালয় – নোটিশ", "https://mopa.gov.bd/pages/notices", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 5, 5,
            "/pages/notices/", null, "Cadre and service-related government notices. " + PortalNote),
        new("Cabinet Division – Notices", "মন্ত্রিপরিষদ বিভাগ – নোটিশ", "https://cabinet.gov.bd/pages/notices", ContentExtractionMethod.HtmlExtraction, "Official", "bn", 5, 5,
            "/pages/notices/", null, "Government notices and circulars. " + PortalNote),
        new("BSS News – Sitemap", "বাসস – সাইটম্যাপ", "https://www.bssnews.net", ContentExtractionMethod.Sitemap, "News", "mixed", 20, 4,
            null, null,
            "Bangladesh Sangbad Sangstha news for current affairs. robots.txt allows crawling (Content-Signal: search=yes, ai-train=no); only titles, links and dates are kept and nothing is used for AI training.",
            "https://www.bssnews.net/sitemap.xml", Robots: RobotsPolicy.Allowed),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var existing = (await dbContext.ContentSources.Select(source => source.BaseUrl).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var added = 0;
        foreach (var seed in ReviewSeeds.Where(seed => !existing.Contains(seed.BaseUrl)))
        {
            var hasSitemap = seed.SitemapUrl is not null;
            var notes = $"robots.txt checked 2026-12-09: {seed.RobotsFinding}. {TermsPending}{(seed.Extra is null ? string.Empty : " " + seed.Extra)}";
            dbContext.ContentSources.Add(new ContentSource
            {
                Id = Guid.NewGuid(),
                Name = seed.Name,
                LocalizedName = seed.LocalizedName,
                SourceType = hasSitemap ? ContentSourceType.Sitemap : ContentSourceType.Website,
                // A sitemap is the preferred, least intrusive way in. Without a confirmed feed, sitemap or API the extraction method
                // stays manual-only: HTML extraction is chosen by an administrator, and only if the site's terms allow it.
                ExtractionMethod = hasSitemap ? ContentExtractionMethod.Sitemap : ContentExtractionMethod.ManualOnly,
                BaseUrl = seed.BaseUrl,
                SitemapUrl = seed.SitemapUrl,
                AllowedContentTypes = hasSitemap ? "application/xml,text/xml" : null,
                Category = seed.Category,
                Language = seed.Language,
                Priority = seed.Priority,
                Reliability = seed.Reliability,
                ScanIntervalMinutes = 1440,
                RetentionPolicy = ContentRetentionPolicy.LinkAndMetadataOnly,
                RequiresVerification = true,
                RightsNote = seed.RightsNote,
                Notes = notes.Length <= 2000 ? notes : notes[..2000],
                RobotsPolicy = seed.Robots,
                RobotsCheckedAt = ReviewListCheckedAt,
                VerificationStatus = ContentSourceVerificationStatus.Unverified,
                IsEnabled = false,
                CreatedById = Guid.Empty, // System-created.
                CreatedAt = now,
                UpdatedAt = now,
            });
            added++;
        }

        foreach (var seed in Seeds.Where(seed => !existing.Contains(seed.BaseUrl)))
        {
            var isSitemap = seed.Method == ContentExtractionMethod.Sitemap;
            dbContext.ContentSources.Add(new ContentSource
            {
                Id = Guid.NewGuid(),
                Name = seed.Name,
                LocalizedName = seed.LocalizedName,
                SourceType = isSitemap ? ContentSourceType.Sitemap : ContentSourceType.Website,
                ExtractionMethod = seed.Method,
                BaseUrl = seed.BaseUrl,
                SitemapUrl = seed.SitemapUrl,
                Category = seed.Category,
                Language = seed.Language,
                Priority = seed.Priority,
                Reliability = seed.Reliability,
                ScanIntervalMinutes = 1440,
                RetentionPolicy = isSitemap ? ContentRetentionPolicy.LinkAndMetadataOnly : ContentRetentionPolicy.ExcerptAndSummary,
                IncludePatterns = seed.Include,
                ExcludePatterns = seed.Include is null ? null : string.Join('\n', BpscExclude),
                RequiresVerification = true,
                Notes = seed.Notes,
                IsEnabled = seed.Enabled,
                RobotsPolicy = seed.Robots,
                RobotsCheckedAt = ExistingSeedsCheckedAt,
                VerificationStatus = ContentSourceVerificationStatus.Unverified,
                CreatedById = Guid.Empty, // System-created.
                CreatedAt = now,
                UpdatedAt = now,
            });
            added++;
        }

        if (added > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} content sources.", added);
        }
    }
}
