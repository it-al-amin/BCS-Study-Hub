using BCSStudyHub.Application.Syllabus;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Persistence;
using BCSStudyHub.Infrastructure.Syllabus;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BCSStudyHub.Api.Tests;

/// <summary>Chapter -> Topic -> Subtopic placement rules and chapter exclusion from learner progress.</summary>
public sealed class SyllabusHierarchyTests
{
    private readonly ApplicationDbContext dbContext;
    private readonly SyllabusService service;
    private readonly SyllabusVersion draftVersion;
    private readonly SyllabusSubject draftSubject;
    private readonly Paper paperOne;
    private readonly Paper paperTwo;

    public SyllabusHierarchyTests()
    {
        dbContext = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var stage = new ExamStage { Id = Guid.NewGuid(), Code = "Written", Name = "Written", LocalizedName = "লিখিত" };
        var subject = new Subject { Id = Guid.NewGuid(), Code = "BA", Name = "Bangladesh Affairs" };
        draftVersion = new SyllabusVersion { Id = Guid.NewGuid(), ExamStage = stage, VersionLabel = "Draft", Status = SyllabusVersionStatus.Draft };
        draftSubject = new SyllabusSubject { Id = Guid.NewGuid(), SyllabusVersion = draftVersion, Subject = subject };
        paperOne = new Paper { Id = Guid.NewGuid(), SyllabusSubject = draftSubject, Code = "P1", Name = "Paper 1" };
        paperTwo = new Paper { Id = Guid.NewGuid(), SyllabusSubject = draftSubject, Code = "P2", Name = "Paper 2" };
        dbContext.AddRange(paperOne, paperTwo);
        dbContext.SaveChanges();
        service = new SyllabusService(dbContext, new HttpContextAccessor());
    }

    private Task<SyllabusItemDto> Create(SyllabusItemKindRequest kind, string title, Guid? paperId, Guid? parentId) =>
        service.CreateItemAsync(kind, new CreateSyllabusItemRequest(draftSubject.Id, paperId, parentId, title, null, 0, "Unverified"), default);

    [Fact]
    public async Task BuildsChapterTopicSubtopicHierarchy()
    {
        var chapter = await Create(SyllabusItemKindRequest.Chapter, "Constitution", paperOne.Id, null);
        var topic = await Create(SyllabusItemKindRequest.Topic, "Fundamental rights", paperOne.Id, chapter.Id);
        var subtopic = await Create(SyllabusItemKindRequest.Subtopic, "Right to life", paperOne.Id, topic.Id);

        Assert.Equal("Chapter", chapter.Kind);
        Assert.Equal(chapter.Id, topic.ParentId);
        Assert.Equal(topic.Id, subtopic.ParentId);

        var tree = await service.GetTreeAsync(draftVersion.Id, null, includeUnpublished: true, default);
        var root = Assert.Single(Assert.Single(tree!.Subjects).Items);
        Assert.Equal("Chapter", root.Kind);
        Assert.Equal("Right to life", Assert.Single(Assert.Single(root.Children).Children).Title);
    }

    [Fact]
    public async Task RootLevelTopicsRemainValid()
    {
        var topic = await Create(SyllabusItemKindRequest.Topic, "Legacy root topic", paperOne.Id, null);
        var subtopic = await Create(SyllabusItemKindRequest.Subtopic, "Child", paperOne.Id, topic.Id);
        Assert.Null(topic.ParentId);
        Assert.Equal(topic.Id, subtopic.ParentId);
    }

    [Fact]
    public async Task RejectsInvalidPlacement()
    {
        var chapter = await Create(SyllabusItemKindRequest.Chapter, "Chapter", paperOne.Id, null);
        var topic = await Create(SyllabusItemKindRequest.Topic, "Topic", paperOne.Id, chapter.Id);

        // chapter under anything, topic under topic, subtopic under chapter or at the root
        await Assert.ThrowsAsync<SyllabusException>(() => Create(SyllabusItemKindRequest.Chapter, "Nested", paperOne.Id, chapter.Id));
        await Assert.ThrowsAsync<SyllabusException>(() => Create(SyllabusItemKindRequest.Topic, "Topic in topic", paperOne.Id, topic.Id));
        await Assert.ThrowsAsync<SyllabusException>(() => Create(SyllabusItemKindRequest.Subtopic, "Sub in chapter", paperOne.Id, chapter.Id));
        await Assert.ThrowsAsync<SyllabusException>(() => Create(SyllabusItemKindRequest.Subtopic, "Orphan subtopic", paperOne.Id, null));
    }

    [Fact]
    public async Task ChildMustShareThePaperOfItsParent()
    {
        var chapter = await Create(SyllabusItemKindRequest.Chapter, "Chapter", paperOne.Id, null);
        var ex = await Assert.ThrowsAsync<SyllabusException>(() => Create(SyllabusItemKindRequest.Topic, "Other paper", paperTwo.Id, chapter.Id));
        Assert.Contains("same paper", ex.Message);
    }

    [Fact]
    public async Task ItemWithChildrenCannotMoveToAnotherPaper()
    {
        var chapter = await Create(SyllabusItemKindRequest.Chapter, "Chapter", paperOne.Id, null);
        await Create(SyllabusItemKindRequest.Topic, "Topic", paperOne.Id, chapter.Id);

        var ex = await Assert.ThrowsAsync<SyllabusException>(() => service.UpdateItemAsync(
            chapter.Id, new UpdateSyllabusItemRequest(paperTwo.Id, null, "Chapter", null, 0, "Unverified"), default));
        Assert.Contains("child items", ex.Message);
    }

    [Fact]
    public async Task ChapterWithChildrenCannotBeDeleted()
    {
        var chapter = await Create(SyllabusItemKindRequest.Chapter, "Chapter", paperOne.Id, null);
        var topic = await Create(SyllabusItemKindRequest.Topic, "Topic", paperOne.Id, chapter.Id);

        await Assert.ThrowsAsync<SyllabusException>(() => service.DeleteItemAsync(chapter.Id, default));
        Assert.True(await service.DeleteItemAsync(topic.Id, default));
        Assert.True(await service.DeleteItemAsync(chapter.Id, default));
    }

    [Fact]
    public async Task ChaptersAreExcludedFromLearnerProgress()
    {
        var published = new SyllabusVersion { Id = Guid.NewGuid(), ExamStage = draftVersion.ExamStage, VersionLabel = "Live", Status = SyllabusVersionStatus.Published };
        var mapping = new SyllabusSubject { Id = Guid.NewGuid(), SyllabusVersion = published, Subject = draftSubject.Subject };
        var chapter = new SyllabusItem { Id = Guid.NewGuid(), SyllabusSubject = mapping, Kind = SyllabusItemKind.Chapter, Title = "Chapter" };
        var topic = new SyllabusItem { Id = Guid.NewGuid(), SyllabusSubject = mapping, Parent = chapter, Kind = SyllabusItemKind.Topic, Title = "Topic" };
        dbContext.AddRange(chapter, topic);
        await dbContext.SaveChangesAsync();
        var user = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<SyllabusException>(() => service.SetProgressAsync(user, chapter.Id, true, default));
        Assert.Equal(StatusCodes.Status400BadRequest, ex.StatusCode);
        Assert.True(await service.SetProgressAsync(user, topic.Id, true, default));

        var progress = await service.GetProgressAsync(user, published.Id, default);
        Assert.Equal(1, progress.TotalItems);
        Assert.Equal(1, progress.CompletedItems);
    }

    [Fact]
    public void RequestKindsMatchDomainKinds()
    {
        // UpdateItemAsync casts the stored kind to the request enum, so both enums must stay aligned.
        foreach (var name in Enum.GetNames<SyllabusItemKind>())
        {
            Assert.Equal((int)Enum.Parse<SyllabusItemKind>(name), (int)Enum.Parse<SyllabusItemKindRequest>(name));
        }

        Assert.Equal(Enum.GetNames<SyllabusItemKind>().Length, Enum.GetNames<SyllabusItemKindRequest>().Length);
    }
}
