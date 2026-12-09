using System.Reflection;
using BCSStudyHub.Api.Controllers;
using BCSStudyHub.Application.Ai;
using BCSStudyHub.Application.Authorization;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Admin;
using BCSStudyHub.Infrastructure.Ai;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Api.Tests;

public sealed class PipelineOverviewTests : IDisposable
{
    private readonly ApplicationDbContext db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private PipelineOverviewService Service()
    {
        var options = Options.Create(new AiOptions { DailyTokenBudget = 1000 });
        return new PipelineOverviewService(db, new AiCallRunner(db, new NoAi(), options, TimeProvider.System, NullLogger<AiCallRunner>.Instance), TimeProvider.System);
    }

    [Fact]
    public async Task Empty_system_reports_zeros_without_error()
    {
        var overview = await Service().GetAsync(default);
        Assert.Equal(0, overview.Sources.Total);
        Assert.Equal(0, overview.Queues.McqDrafts);
        Assert.Null(overview.LastJobRun);
        Assert.Equal(1000, overview.Ai.DailyTokenBudget);
    }

    [Fact]
    public async Task Counts_sources_queues_ai_usage_and_job_failures()
    {
        db.ContentSources.Add(new ContentSource { Id = Guid.NewGuid(), Name = "A", BaseUrl = "https://a.example/", Category = "x", Language = "en", IsEnabled = true, Health = ContentSourceHealth.Failing, VerificationStatus = ContentSourceVerificationStatus.Verified });
        db.ContentSources.Add(new ContentSource { Id = Guid.NewGuid(), Name = "B", BaseUrl = "https://b.example/", Category = "x", Language = "en", VerificationStatus = ContentSourceVerificationStatus.Restricted });
        db.McqQuestions.Add(new McqQuestion { Id = Guid.NewGuid(), SyllabusItemId = Guid.NewGuid(), Prompt = "q", Status = McqContentStatus.Draft });
        db.McqQuestions.Add(new McqQuestion { Id = Guid.NewGuid(), SyllabusItemId = Guid.NewGuid(), Prompt = "q2", Status = McqContentStatus.Published });
        db.AiUsageRecords.Add(new AiUsageRecord { Id = Guid.NewGuid(), Purpose = "t", Provider = "p", Model = "m", InputTokens = 100, OutputTokens = 50, Succeeded = true, CreatedAt = DateTimeOffset.UtcNow });
        db.AiUsageRecords.Add(new AiUsageRecord { Id = Guid.NewGuid(), Purpose = "t", Provider = "p", Model = "m", Succeeded = false, ErrorCode = "rate_limited", CreatedAt = DateTimeOffset.UtcNow });
        db.ScheduledJobRuns.Add(new ScheduledJobRun { Id = Guid.NewGuid(), JobName = "j", SlotDate = DateOnly.FromDateTime(DateTime.UtcNow), Status = ScheduledJobRunStatus.Failed, StartedAt = DateTimeOffset.UtcNow, Error = new string('x', 900) });
        await db.SaveChangesAsync();

        var overview = await Service().GetAsync(default);

        Assert.Equal(2, overview.Sources.Total);
        Assert.Equal(1, overview.Sources.Enabled);
        Assert.Equal(1, overview.Sources.Failing);
        Assert.Equal(1, overview.Sources.Restricted);
        Assert.Equal(1, overview.Queues.McqDrafts);
        Assert.Equal(150, overview.Ai.TokensToday);
        Assert.Equal(1, overview.Ai.FailedCallsToday);
        Assert.Equal(1, overview.JobRunsFailedLast7Days);
        Assert.Equal(300, overview.LastJobRun!.Error!.Length);
    }

    [Fact]
    public void Endpoint_requires_admin_access()
    {
        Assert.Contains(typeof(PipelineOverviewController).GetCustomAttributes<AuthorizeAttribute>(), attribute => attribute.Policy == PermissionCodes.AdminAccess);
    }

    public void Dispose() => db.Dispose();

    private sealed class NoAi : IAiProvider
    {
        public string Name => "Fake";
        public string Model => "m";
        public bool IsConfigured => true;
        public Task<AiResult> CompleteAsync(AiRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException();
    }
}
