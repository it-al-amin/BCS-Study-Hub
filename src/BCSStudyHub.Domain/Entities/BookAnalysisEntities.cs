namespace BCSStudyHub.Domain.Entities;

/// <summary>Draft = waiting for a person; Applied = approved chapters were written to the book; Discarded/Failed = nothing was written.</summary>
public enum BookAnalysisStatus
{
    Draft,
    Applied,
    Discarded,
    Failed,
}

public enum BookChapterDraftStatus
{
    Draft,
    Approved,
    Rejected,
}

/// <summary>A proposed chapter outline for an uploaded PDF. It never changes the library until a person approves chapters and applies them.</summary>
public sealed class BookAnalysis
{
    public Guid Id { get; set; }
    public Guid ResourceId { get; set; }
    public LibraryResource Resource { get; set; } = null!;
    public Guid FileId { get; set; }
    public BookAnalysisStatus Status { get; set; } = BookAnalysisStatus.Draft;

    /// <summary>"Outline" (the PDF's own bookmarks, no AI) or "ContentsPage" (AI read the contents pages).</summary>
    public string Method { get; set; } = string.Empty;

    public int PageCount { get; set; }
    public int OcrPages { get; set; }

    /// <summary>True when the model saw excerpts of the book (so the rights basis had to permit it).</summary>
    public bool UsedAi { get; set; }

    /// <summary>True when printed page numbers could not be matched to PDF pages, so page ranges may be off.</summary>
    public bool PageOffsetUnverified { get; set; }

    public string? ErrorCode { get; set; }
    public Guid CreatedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? AppliedById { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
    public ICollection<BookChapterDraft> Chapters { get; set; } = [];
}

public sealed class BookChapterDraft
{
    public Guid Id { get; set; }
    public Guid AnalysisId { get; set; }
    public BookAnalysis Analysis { get; set; } = null!;
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? StartPage { get; set; }
    public int? EndPage { get; set; }

    /// <summary>Short neutral AI summary of the chapter opening. Draft text: it is copied to the book only if the chapter is approved.</summary>
    public string? Summary { get; set; }

    public BookChapterDraftStatus Status { get; set; } = BookChapterDraftStatus.Draft;
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public ICollection<BookChapterDraftTopic> Topics { get; set; } = [];
}

public sealed class BookChapterDraftTopic
{
    public Guid Id { get; set; }
    public Guid ChapterDraftId { get; set; }
    public BookChapterDraft ChapterDraft { get; set; } = null!;
    public Guid SyllabusItemId { get; set; }
    public SyllabusItem SyllabusItem { get; set; } = null!;
    public int Confidence { get; set; }
    public string Rationale { get; set; } = string.Empty;
}
