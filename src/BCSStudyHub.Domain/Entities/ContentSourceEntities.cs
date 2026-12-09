namespace BCSStudyHub.Domain.Entities;

public enum ContentSourceType
{
    Website,
    RssFeed,
    AtomFeed,
    Sitemap,
    OfficialApi,
    DocumentRepository,
    UserProvided,
}

/// <summary>How content is acquired from the source. Only methods the source's terms and robots.txt permit may be used.</summary>
public enum ContentExtractionMethod
{
    ManualOnly,
    Feed,
    Sitemap,
    HtmlExtraction,
    DocumentDiscovery,
    Api,
}

/// <summary>What may be kept from a source: this limits extraction, not just display.</summary>
public enum ContentRetentionPolicy
{
    LinkAndMetadataOnly,
    ExcerptAndSummary,
    FullTextPermitted,
}

public enum ContentSourceStatus
{
    Active,
    Archived,
}

public enum ContentSourceHealth
{
    NeverScanned,
    Healthy,
    NeedsAttention,
    Failing,
}

public enum ContentScanStatus
{
    Queued,
    Running,
    Succeeded,
    PartiallySucceeded,
    Failed,
    Cancelled,
}

public enum ContentScanTrigger
{
    Scheduled,
    Manual,
    Retry,
}

/// <summary>
/// A person's review of a source's robots.txt, terms of use, API policy and licence. A source can only be enabled,
/// and only scanned by the daily job, while it is <see cref="Verified"/> (and the review is not stale).
/// </summary>
public enum ContentSourceVerificationStatus
{
    Unverified,
    Verified,

    /// <summary>The site restricts automated access or reuse; it stays disabled.</summary>
    Restricted,
}

/// <summary>What the last robots.txt check found for the source's host.</summary>
public enum RobotsPolicy
{
    Unchecked,

    /// <summary>robots.txt exists and does not block the crawler from the source's base URL.</summary>
    Allowed,

    /// <summary>No robots.txt (a 4xx answer). This is not a licence to crawl; the polite-crawling limits still apply.</summary>
    Absent,

    /// <summary>robots.txt blocks the crawler from the source's base URL.</summary>
    Restricted,

    /// <summary>robots.txt could not be read (network failure, 5xx or 429), so the crawler must stay away.</summary>
    Unreachable,
}

public sealed class ContentSource
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LocalizedName { get; set; }
    public ContentSourceType SourceType { get; set; }
    public ContentExtractionMethod ExtractionMethod { get; set; } = ContentExtractionMethod.ManualOnly;
    public string BaseUrl { get; set; } = string.Empty;
    public string? FeedUrl { get; set; }
    public string? SitemapUrl { get; set; }

    /// <summary>Configurable grouping such as "Official", "News", "Education"; a string so admins can edit it.</summary>
    public string Category { get; set; } = "General";

    /// <summary>Content language: "bn", "en" or "mixed".</summary>
    public string Language { get; set; } = "bn";

    /// <summary>Lower numbers are scanned first; official sources use low numbers.</summary>
    public int Priority { get; set; } = 100;

    /// <summary>1 (unreliable) to 5 (authoritative).</summary>
    public int Reliability { get; set; } = 3;

    public int ScanIntervalMinutes { get; set; } = 1440;
    public ContentRetentionPolicy RetentionPolicy { get; set; } = ContentRetentionPolicy.LinkAndMetadataOnly;

    /// <summary>One URL pattern per line. An empty include list means "everything on the host".</summary>
    public string? IncludePatterns { get; set; }
    public string? ExcludePatterns { get; set; }

    public bool RequiresVerification { get; set; } = true;
    public string? RightsNote { get; set; }
    public string? Notes { get; set; }

    /// <summary>
    /// Comma-separated MIME types the scanner may accept from this source (for example "application/xml,text/xml").
    /// Empty means the scanner's defaults for the extraction method. It can only narrow, never widen, those defaults.
    /// </summary>
    public string? AllowedContentTypes { get; set; }

    public RobotsPolicy RobotsPolicy { get; set; } = RobotsPolicy.Unchecked;
    public DateTimeOffset? RobotsCheckedAt { get; set; }
    public ContentSourceVerificationStatus VerificationStatus { get; set; } = ContentSourceVerificationStatus.Unverified;
    public DateTimeOffset? LastVerifiedAt { get; set; }
    public Guid? VerifiedById { get; set; }
    public bool IsEnabled { get; set; }
    public ContentSourceStatus Status { get; set; } = ContentSourceStatus.Active;
    public ContentSourceHealth Health { get; set; } = ContentSourceHealth.NeverScanned;
    public DateTimeOffset? LastScanAt { get; set; }
    public DateTimeOffset? LastSuccessAt { get; set; }
    public string? LastError { get; set; }
    public int ConsecutiveFailures { get; set; }
    public Guid CreatedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<ContentSourceScan> Scans { get; set; } = [];
}

public sealed class ContentSourceScan
{
    public Guid Id { get; set; }
    public Guid SourceId { get; set; }
    public ContentSource Source { get; set; } = null!;
    public ContentScanTrigger Trigger { get; set; }
    public ContentScanStatus Status { get; set; } = ContentScanStatus.Queued;
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? RequestedById { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int DiscoveredCount { get; set; }
    public int UpdatedCount { get; set; }
    public int UnchangedCount { get; set; }
    public int FailedCount { get; set; }
    public string? ErrorMessage { get; set; }
}
