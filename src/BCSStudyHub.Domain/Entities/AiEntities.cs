namespace BCSStudyHub.Domain.Entities;

/// <summary>AI output is always a Draft. Only a human reviewer moves it to Approved or Rejected; the AI never verifies itself.</summary>
public enum AiSuggestionStatus
{
    Draft,
    Approved,
    Rejected,
}

/// <summary>A proposed link between discovered content and a syllabus topic. It changes nothing else until a person approves it.</summary>
public sealed class ContentTopicSuggestion
{
    public Guid Id { get; set; }
    public Guid ContentId { get; set; }
    public DiscoveredContent Content { get; set; } = null!;
    public Guid SyllabusItemId { get; set; }
    public SyllabusItem SyllabusItem { get; set; } = null!;

    /// <summary>The content version that was classified, so a later change to the content is visible.</summary>
    public int ContentVersion { get; set; }

    /// <summary>Model-reported confidence, 0-100. A hint for reviewers, never a verification.</summary>
    public int Confidence { get; set; }

    public string Rationale { get; set; } = string.Empty;
    public AiSuggestionStatus Status { get; set; } = AiSuggestionStatus.Draft;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public Guid? UsageId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
}

/// <summary>One model call: what it was for and what it cost in tokens. No prompt or response text and no keys are stored.</summary>
public sealed class AiUsageRecord
{
    public Guid Id { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public bool Succeeded { get; set; }
    public string? ErrorCode { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? RequestedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
