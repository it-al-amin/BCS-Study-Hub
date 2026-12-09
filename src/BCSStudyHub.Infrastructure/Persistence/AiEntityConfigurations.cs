using BCSStudyHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BCSStudyHub.Infrastructure.Persistence;

internal sealed class ContentTopicSuggestionConfiguration : IEntityTypeConfiguration<ContentTopicSuggestion>
{
    public void Configure(EntityTypeBuilder<ContentTopicSuggestion> builder)
    {
        builder.ToTable("ContentTopicSuggestions");
        builder.HasKey(suggestion => suggestion.Id);
        builder.Property(suggestion => suggestion.Rationale).HasMaxLength(600).IsRequired();
        // Status is a concurrency token (no schema change): of two simultaneous reviews exactly one succeeds.
        builder.Property(suggestion => suggestion.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
        builder.Property(suggestion => suggestion.Provider).HasMaxLength(32).IsRequired();
        builder.Property(suggestion => suggestion.Model).HasMaxLength(80).IsRequired();
        builder.Property(suggestion => suggestion.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(suggestion => suggestion.ReviewedAt).HasColumnType("datetime(6)");
        builder.HasOne(suggestion => suggestion.Content).WithMany().HasForeignKey(suggestion => suggestion.ContentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(suggestion => suggestion.SyllabusItem).WithMany().HasForeignKey(suggestion => suggestion.SyllabusItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(suggestion => new { suggestion.ContentId, suggestion.SyllabusItemId }).IsUnique();
        builder.HasIndex(suggestion => new { suggestion.Status, suggestion.CreatedAt });
    }
}

internal sealed class AiUsageRecordConfiguration : IEntityTypeConfiguration<AiUsageRecord>
{
    public void Configure(EntityTypeBuilder<AiUsageRecord> builder)
    {
        builder.ToTable("AiUsageRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Purpose).HasMaxLength(60).IsRequired();
        builder.Property(record => record.Provider).HasMaxLength(32).IsRequired();
        builder.Property(record => record.Model).HasMaxLength(80).IsRequired();
        builder.Property(record => record.ErrorCode).HasMaxLength(60);
        builder.Property(record => record.CreatedAt).HasColumnType("datetime(6)");
        builder.HasIndex(record => record.CreatedAt);
    }
}

internal sealed class StudyMaterialConfiguration : IEntityTypeConfiguration<StudyMaterial>
{
    public void Configure(EntityTypeBuilder<StudyMaterial> builder)
    {
        builder.ToTable("StudyMaterials");
        builder.HasKey(material => material.Id);
        builder.Property(material => material.Title).HasMaxLength(200).IsRequired();
        builder.Property(material => material.Body).HasMaxLength(20000).IsRequired();
        builder.Property(material => material.Origin).HasConversion<string>().HasMaxLength(16);
        // Status is a concurrency token: of two simultaneous transitions (e.g. review and withdraw) only one saves.
        builder.Property(material => material.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
        builder.Property(material => material.Provider).HasMaxLength(32);
        builder.Property(material => material.Model).HasMaxLength(80);
        builder.Property(material => material.ReviewNote).HasMaxLength(500);
        builder.Property(material => material.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(material => material.UpdatedAt).HasColumnType("datetime(6)");
        builder.Property(material => material.SubmittedAt).HasColumnType("datetime(6)");
        builder.Property(material => material.ReviewedAt).HasColumnType("datetime(6)");
        builder.Property(material => material.PublishedAt).HasColumnType("datetime(6)");
        builder.HasOne(material => material.SyllabusItem).WithMany().HasForeignKey(material => material.SyllabusItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(material => new { material.SyllabusItemId, material.Status });
    }
}

internal sealed class StudyMaterialSourceConfiguration : IEntityTypeConfiguration<StudyMaterialSource>
{
    public void Configure(EntityTypeBuilder<StudyMaterialSource> builder)
    {
        builder.ToTable("StudyMaterialSources");
        builder.HasKey(source => source.Id);
        builder.Property(source => source.Citation).HasMaxLength(500);
        builder.HasOne(source => source.Material).WithMany(material => material.Sources).HasForeignKey(source => source.MaterialId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(source => source.DiscoveredContent).WithMany().HasForeignKey(source => source.DiscoveredContentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(source => source.MaterialId);
        builder.HasIndex(source => source.DiscoveredContentId);
    }
}

internal sealed class BookAnalysisConfiguration : IEntityTypeConfiguration<BookAnalysis>
{
    public void Configure(EntityTypeBuilder<BookAnalysis> builder)
    {
        builder.ToTable("BookAnalyses");
        builder.HasKey(analysis => analysis.Id);
        // Status is a concurrency token: apply and discard cannot both win.
        builder.Property(analysis => analysis.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
        builder.Property(analysis => analysis.Method).HasMaxLength(24).IsRequired();
        builder.Property(analysis => analysis.ErrorCode).HasMaxLength(60);
        builder.Property(analysis => analysis.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(analysis => analysis.AppliedAt).HasColumnType("datetime(6)");
        builder.HasOne(analysis => analysis.Resource).WithMany().HasForeignKey(analysis => analysis.ResourceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(analysis => new { analysis.ResourceId, analysis.CreatedAt });
    }
}

internal sealed class BookChapterDraftConfiguration : IEntityTypeConfiguration<BookChapterDraft>
{
    public void Configure(EntityTypeBuilder<BookChapterDraft> builder)
    {
        builder.ToTable("BookChapterDrafts");
        builder.HasKey(chapter => chapter.Id);
        builder.Property(chapter => chapter.Title).HasMaxLength(300).IsRequired();
        builder.Property(chapter => chapter.Summary).HasMaxLength(1000);
        builder.Property(chapter => chapter.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
        builder.Property(chapter => chapter.ReviewedAt).HasColumnType("datetime(6)");
        builder.HasOne(chapter => chapter.Analysis).WithMany(analysis => analysis.Chapters).HasForeignKey(chapter => chapter.AnalysisId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(chapter => new { chapter.AnalysisId, chapter.Number }).IsUnique();
    }
}

internal sealed class BookChapterDraftTopicConfiguration : IEntityTypeConfiguration<BookChapterDraftTopic>
{
    public void Configure(EntityTypeBuilder<BookChapterDraftTopic> builder)
    {
        builder.ToTable("BookChapterDraftTopics");
        builder.HasKey(topic => topic.Id);
        builder.Property(topic => topic.Rationale).HasMaxLength(600).IsRequired();
        builder.HasOne(topic => topic.ChapterDraft).WithMany(chapter => chapter.Topics).HasForeignKey(topic => topic.ChapterDraftId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(topic => topic.SyllabusItem).WithMany().HasForeignKey(topic => topic.SyllabusItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(topic => new { topic.ChapterDraftId, topic.SyllabusItemId }).IsUnique();
    }
}
