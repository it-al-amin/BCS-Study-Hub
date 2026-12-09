namespace BCSStudyHub.Domain.Entities;

/// <summary>Draft -> InReview -> Approved -> Published. Only people move a material along; the AI only ever creates Drafts.</summary>
public enum StudyMaterialStatus
{
    Draft,
    InReview,
    Approved,
    Published,
    Rejected,
    Archived,
}

public enum StudyMaterialOrigin
{
    Manual,
    AiDraft,
}

/// <summary>Study notes for one syllabus topic or subtopic. Learners see it only while Published.</summary>
public sealed class StudyMaterial
{
    public Guid Id { get; set; }
    public Guid SyllabusItemId { get; set; }
    public SyllabusItem SyllabusItem { get; set; } = null!;
    public string Title { get; set; } = string.Empty;

    /// <summary>Markdown. For AI drafts, claims carry [n] markers that match <see cref="Sources"/>.</summary>
    public string Body { get; set; } = string.Empty;

    public StudyMaterialOrigin Origin { get; set; }
    public string? Provider { get; set; }
    public string? Model { get; set; }
    public Guid? UsageId { get; set; }
    public StudyMaterialStatus Status { get; set; } = StudyMaterialStatus.Draft;

    /// <summary>Increases with every edit, so a reviewer can tell which text an approval covers.</summary>
    public int Version { get; set; } = 1;

    public Guid CreatedById { get; set; }
    public Guid LastEditedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public ICollection<StudyMaterialSource> Sources { get; set; } = [];
}

/// <summary>Where a material's content came from: a discovered item, a typed citation, or both. A material needs at least one to be submitted.</summary>
public sealed class StudyMaterialSource
{
    public Guid Id { get; set; }
    public Guid MaterialId { get; set; }
    public StudyMaterial Material { get; set; } = null!;
    public Guid? DiscoveredContentId { get; set; }
    public DiscoveredContent? DiscoveredContent { get; set; }
    public string? Citation { get; set; }
    public int SortOrder { get; set; }
}
