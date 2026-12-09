using BCSStudyHub.Application.ContentSources;
using BCSStudyHub.Application.CurrentAffairs;
using BCSStudyHub.Domain.Entities;

namespace BCSStudyHub.Infrastructure.ContentSources;

/// <summary>
/// The single place that decides whether a source may be enabled and scanned by the daily job.
/// A source needs a current human verification and a robots finding that permits crawling.
/// </summary>
internal static class SourceVerificationRules
{
    /// <summary>The official-source directory's freshness window, reused so the two verification rules cannot drift apart.</summary>
    public static readonly TimeSpan ValidFor = TimeSpan.FromDays(CurrentAffairsRules.MaxVerificationAgeDays);

    public static bool RobotsPermitsCrawling(RobotsPolicy policy) => policy is RobotsPolicy.Allowed or RobotsPolicy.Absent;

    public static bool IsVerifiedNow(ContentSource source, DateTimeOffset now) =>
        source.VerificationStatus == ContentSourceVerificationStatus.Verified
        && source.LastVerifiedAt is { } verifiedAt
        && now - verifiedAt <= ValidFor;

    public static DateTimeOffset? ExpiresAt(ContentSource source) =>
        source.VerificationStatus == ContentSourceVerificationStatus.Verified ? source.LastVerifiedAt + ValidFor : null;

    /// <summary>Why the source may not be enabled, or null when it may.</summary>
    public static string? EnableBlockedReason(ContentSource source, DateTimeOffset now)
    {
        if (source.Status == ContentSourceStatus.Archived)
        {
            return "The source is archived. Restore it first.";
        }

        if (source.VerificationStatus == ContentSourceVerificationStatus.Restricted)
        {
            return "The source is marked restricted: its site limits automated access or reuse.";
        }

        if (source.VerificationStatus != ContentSourceVerificationStatus.Verified)
        {
            return "The source has not been verified. Check its robots.txt, terms of use, API policy and licence, then record the review.";
        }

        if (!IsVerifiedNow(source, now))
        {
            return "The verification is more than a year old. Review the source again.";
        }

        if (!RobotsPermitsCrawling(source.RobotsPolicy))
        {
            return $"The robots.txt finding is '{source.RobotsPolicy}', which does not permit crawling.";
        }

        return null;
    }

    /// <summary>
    /// True when an edit changes what a reviewer approved: where the content comes from, how it is fetched, or how much of
    /// it is kept. The edit then clears the verification and switches the source off until it is reviewed again.
    /// </summary>
    public static bool EditInvalidatesVerification(ContentSource source, ContentSourceInput input)
    {
        var retention = Enum.Parse<ContentRetentionPolicy>(input.RetentionPolicy, true);
        return !string.Equals(source.BaseUrl, input.BaseUrl.Trim(), StringComparison.OrdinalIgnoreCase)
               || !string.Equals(source.FeedUrl ?? string.Empty, input.FeedUrl?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase)
               || !string.Equals(source.SitemapUrl ?? string.Empty, input.SitemapUrl?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase)
               || source.ExtractionMethod != Enum.Parse<ContentExtractionMethod>(input.ExtractionMethod, true)
               || retention > source.RetentionPolicy; // The enum is ordered from least to most retained.
    }
}
