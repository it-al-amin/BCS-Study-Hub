using System.ComponentModel.DataAnnotations;
using System.Net;
using BCSStudyHub.Application.Common;
using BCSStudyHub.Domain.Entities;

namespace BCSStudyHub.Application.ContentSources;

/// <summary>
/// Static, DNS-free checks on a configured source URL. They stop obviously unsafe targets at configuration time;
/// the fetcher (Phase 2) must repeat resolution-based checks (resolved IP, every redirect) before any request.
/// </summary>
public static class SourceUrlRules
{
    private static readonly string[] BlockedHostSuffixes = [".local", ".internal", ".localhost", ".lan", ".home.arpa"];
    private static readonly string[] BlockedHosts = ["localhost", "metadata.google.internal", "metadata"];

    public static string? Validate(string? url, bool required, string field)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return required ? $"{field} is required." : null;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return $"{field} must be an absolute https:// URL.";
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return $"{field} must not contain credentials.";
        }

        if (uri.Port != 443)
        {
            return $"{field} must use the default https port.";
        }

        var host = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
        if (BlockedHosts.Contains(host) || BlockedHostSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.Ordinal)))
        {
            return $"{field} points to a host that is not allowed.";
        }

        if (IPAddress.TryParse(host.Trim('[', ']'), out var address))
        {
            return IsPublic(address) ? null : $"{field} points to a private or reserved address.";
        }

        return host.Contains('.') ? null : $"{field} must use a fully qualified public host name.";
    }

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        if (bytes.Length == 4)
        {
            return !(bytes[0] is 0 or 10 or 127
                     || (bytes[0] == 100 && bytes[1] is >= 64 and <= 127)
                     || (bytes[0] == 169 && bytes[1] == 254)
                     || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                     || (bytes[0] == 192 && bytes[1] == 168)
                     || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0)
                     || bytes[0] >= 224);
        }

        return bytes.Length == 16 && (bytes[0] & 0xFE) != 0xFC;
    }
}

/// <summary>The MIME types a source may be restricted to. Anything else is rejected when the source is saved.</summary>
public static class SourceContentTypes
{
    public static readonly IReadOnlyList<string> Known =
    [
        "text/html", "application/xhtml+xml", "application/xml", "text/xml", "application/rss+xml",
        "application/atom+xml", "application/rdf+xml", "text/plain",
    ];

    /// <summary>Splits a comma-separated list into lower-case, trimmed, distinct types. Null or blank gives an empty list.</summary>
    public static IReadOnlyList<string> Parse(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(type => type.ToLowerInvariant()).Distinct().ToList();

    public static string? Normalize(string? value)
    {
        var types = Parse(value);
        return types.Count == 0 ? null : string.Join(',', types);
    }
}

public sealed record ContentSourceInput : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [StringLength(200)]
    public string? LocalizedName { get; init; }

    [Required]
    public string SourceType { get; init; } = nameof(ContentSourceType.Website);

    [Required]
    public string ExtractionMethod { get; init; } = nameof(ContentExtractionMethod.ManualOnly);

    [Required, StringLength(512)]
    public string BaseUrl { get; init; } = string.Empty;

    [StringLength(512)]
    public string? FeedUrl { get; init; }

    [StringLength(512)]
    public string? SitemapUrl { get; init; }

    [Required, StringLength(60, MinimumLength = 2)]
    public string Category { get; init; } = "General";

    [Required]
    public string Language { get; init; } = "bn";

    [Range(1, 1000)]
    public int Priority { get; init; } = 100;

    [Range(1, 5)]
    public int Reliability { get; init; } = 3;

    [Range(15, 43200)]
    public int ScanIntervalMinutes { get; init; } = 1440;

    [Required]
    public string RetentionPolicy { get; init; } = nameof(ContentRetentionPolicy.LinkAndMetadataOnly);

    [StringLength(2000)]
    public string? IncludePatterns { get; init; }

    [StringLength(2000)]
    public string? ExcludePatterns { get; init; }

    public bool RequiresVerification { get; init; } = true;

    [StringLength(1000)]
    public string? RightsNote { get; init; }

    [StringLength(2000)]
    public string? Notes { get; init; }

    [StringLength(300)]
    public string? AllowedContentTypes { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var type in SourceContentTypes.Parse(AllowedContentTypes).Where(type => !SourceContentTypes.Known.Contains(type)))
        {
            yield return new ValidationResult($"'{type}' is not a supported content type.", [nameof(AllowedContentTypes)]);
        }

        if (!TryEnum<ContentSourceType>(SourceType, out _))
        {
            yield return new ValidationResult("Unknown source type.", [nameof(SourceType)]);
        }

        var methodValid = TryEnum<ContentExtractionMethod>(ExtractionMethod, out var method);
        if (!methodValid)
        {
            yield return new ValidationResult("Unknown extraction method.", [nameof(ExtractionMethod)]);
        }

        var retentionValid = TryEnum<ContentRetentionPolicy>(RetentionPolicy, out var retention);
        if (!retentionValid)
        {
            yield return new ValidationResult("Unknown retention policy.", [nameof(RetentionPolicy)]);
        }

        if (Language is not ("bn" or "en" or "mixed"))
        {
            yield return new ValidationResult("Language must be bn, en or mixed.", [nameof(Language)]);
        }

        foreach (var (value, required, name) in new[]
                 {
                     (BaseUrl, true, nameof(BaseUrl)),
                     (FeedUrl, false, nameof(FeedUrl)),
                     (SitemapUrl, false, nameof(SitemapUrl)),
                 })
        {
            if (SourceUrlRules.Validate(value, required, name) is { } error)
            {
                yield return new ValidationResult(error, [name]);
            }
        }

        if (methodValid && method == ContentExtractionMethod.Feed && string.IsNullOrWhiteSpace(FeedUrl))
        {
            yield return new ValidationResult("Feed extraction needs a feed URL.", [nameof(FeedUrl)]);
        }

        if (methodValid && method == ContentExtractionMethod.Sitemap && string.IsNullOrWhiteSpace(SitemapUrl))
        {
            yield return new ValidationResult("Sitemap extraction needs a sitemap URL.", [nameof(SitemapUrl)]);
        }

        if (retentionValid && retention == ContentRetentionPolicy.FullTextPermitted && string.IsNullOrWhiteSpace(RightsNote))
        {
            yield return new ValidationResult(
                "Keeping full text needs a rights note explaining the permission or licence.", [nameof(RightsNote)]);
        }
    }

    public static bool TryEnum<T>(string? value, out T result) where T : struct, Enum =>
        Enum.TryParse(value, true, out result) && Enum.IsDefined(result) && !int.TryParse(value, out _);
}

public sealed record ContentSourceDto(
    Guid Id,
    string Name,
    string? LocalizedName,
    string SourceType,
    string ExtractionMethod,
    string BaseUrl,
    string? FeedUrl,
    string? SitemapUrl,
    string Category,
    string Language,
    int Priority,
    int Reliability,
    int ScanIntervalMinutes,
    string RetentionPolicy,
    string? IncludePatterns,
    string? ExcludePatterns,
    bool RequiresVerification,
    string? RightsNote,
    string? Notes,
    bool IsEnabled,
    string Status,
    string Health,
    DateTimeOffset? LastScanAt,
    DateTimeOffset? LastSuccessAt,
    string? LastError,
    int ConsecutiveFailures,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? AllowedContentTypes,
    string RobotsPolicy,
    DateTimeOffset? RobotsCheckedAt,
    string VerificationStatus,
    DateTimeOffset? LastVerifiedAt,
    Guid? VerifiedById,
    DateTimeOffset? VerificationExpiresAt,
    bool CanBeEnabled,
    string? EnableBlockedReason);

/// <summary>A reviewer's decision on a source. Verified needs a review note and a robots policy that permits crawling.</summary>
public sealed record ContentSourceVerificationRequest : IValidatableObject
{
    [Required]
    public string Status { get; init; } = nameof(ContentSourceVerificationStatus.Unverified);

    /// <summary>Optional override of the stored robots finding, for example when the server cannot reach robots.txt but a person read it.</summary>
    public string? RobotsPolicy { get; init; }

    [StringLength(1000)]
    public string? Note { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ContentSourceInput.TryEnum<ContentSourceVerificationStatus>(Status, out var status))
        {
            yield return new ValidationResult("Unknown verification status.", [nameof(Status)]);
        }
        else if (status != ContentSourceVerificationStatus.Unverified && (Note is null || Note.Trim().Length < 10))
        {
            yield return new ValidationResult(
                "A review note of at least 10 characters is required: record what was checked (terms of use, API or licence policy).", [nameof(Note)]);
        }

        if (!string.IsNullOrWhiteSpace(RobotsPolicy) && !ContentSourceInput.TryEnum<RobotsPolicy>(RobotsPolicy, out _))
        {
            yield return new ValidationResult("Unknown robots policy.", [nameof(RobotsPolicy)]);
        }
    }
}

public sealed record RobotsCheckResultDto(
    string RobotsPolicy,
    DateTimeOffset CheckedAt,
    string Detail,
    double? CrawlDelaySeconds);

public sealed record ScheduledJobRunDto(
    Guid Id,
    string JobName,
    DateOnly SlotDate,
    string Status,
    int Attempt,
    bool IsCatchUp,
    string LeaseOwner,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? NextAttemptAt,
    int ProcessedCount,
    int SkippedCount,
    string? Summary,
    string? Error);

public sealed record ContentSourceScanDto(
    Guid Id,
    Guid SourceId,
    string SourceName,
    string Trigger,
    string Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    int DiscoveredCount,
    int UpdatedCount,
    int UnchangedCount,
    int FailedCount,
    string? ErrorMessage);

public sealed record ContentSourceCategoryCount(string Category, int Count);

public sealed record ContentSourceSummaryDto(
    int Total,
    int Enabled,
    int Disabled,
    int Archived,
    int NeedsAttention,
    int QueuedScans,
    IReadOnlyList<ContentSourceCategoryCount> ByCategory);

public sealed record ContentSourceQuery(
    string? Search,
    string? Category,
    string? Status,
    bool? Enabled,
    int PageNumber = 1,
    int PageSize = 25);

/// <summary>Reviews and robots checks that gate enabling a source. Kept apart from CRUD so the rules live in one place.</summary>
public interface ISourceVerificationService
{
    Task<ContentSourceDto> SetVerificationAsync(Guid id, ContentSourceVerificationRequest request, Guid actorId, CancellationToken cancellationToken);
    Task<RobotsCheckResultDto> CheckRobotsAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
}

public interface IMonitoringRunService
{
    Task<PagedResponse<ScheduledJobRunDto>> ListRunsAsync(string? jobName, int pageNumber, int pageSize, CancellationToken cancellationToken);
}

public interface IContentSourceService
{
    Task<PagedResponse<ContentSourceDto>> ListAsync(ContentSourceQuery query, CancellationToken cancellationToken);
    Task<ContentSourceDto> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<ContentSourceSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
    Task<ContentSourceDto> CreateAsync(ContentSourceInput input, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceDto> UpdateAsync(Guid id, ContentSourceInput input, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceDto> SetEnabledAsync(Guid id, bool enabled, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceDto> ArchiveAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceDto> RestoreAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceScanDto> RequestScanAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ContentSourceScanDto> RetryScanAsync(Guid scanId, Guid actorId, CancellationToken cancellationToken);
    Task<PagedResponse<ContentSourceScanDto>> ListScansAsync(Guid? sourceId, string? status, int pageNumber, int pageSize, CancellationToken cancellationToken);
}
