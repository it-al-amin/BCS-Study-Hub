using BCSStudyHub.Application.Admin;
using BCSStudyHub.Application.Ai;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Infrastructure.Ai;

/// <summary>
/// The one place AI calls go through: checks the provider is configured, reserves the worst-case tokens against the daily budget
/// (check and reservation are one step under a lock), makes the call, records the real usage, and logs only codes - never prompts,
/// replies or exception text. Every AI feature uses this, so the budget covers them all together.
/// </summary>
public sealed class AiCallRunner(
    ApplicationDbContext db,
    IAiProvider ai,
    IOptions<AiOptions> options,
    TimeProvider clock,
    ILogger<AiCallRunner> logger)
{
    private const string PendingCode = "pending";
    private static readonly SemaphoreSlim ReservationGate = new(1, 1);
    private static readonly TimeSpan ReservationLifetime = TimeSpan.FromMinutes(10);

    public async Task<(AiResult Result, Guid UsageId)> RunAsync(AiRequest request, Guid subjectId, Guid userId, CancellationToken cancellationToken)
    {
        if (!ai.IsConfigured)
        {
            throw new AdminException(503, "AI not configured", "The AI provider is not configured. Set the ANTHROPIC_API_KEY environment variable on the server.");
        }

        var settings = options.Value;
        var outputCap = Math.Min(request.MaxOutputTokens, settings.MaxOutputTokens);
        var estimatedInput = (request.System.Length + request.User.Length) / 3 + 1 + request.ExtraInputTokens;
        var record = new AiUsageRecord
        {
            Id = Guid.NewGuid(), Purpose = request.Purpose, Provider = ai.Name, Model = ai.Model, Succeeded = false, ErrorCode = PendingCode,
            InputTokens = estimatedInput, OutputTokens = outputCap, SubjectId = subjectId, RequestedById = userId, CreatedAt = clock.GetUtcNow(),
        };

        // Several API instances would each hold their own lock; see IMPLEMENTATION_PLAN.md for that remaining limit.
        await ReservationGate.WaitAsync(cancellationToken);
        try
        {
            var used = await GetUsageTodayAsync(cancellationToken);
            if (used.InputTokens + used.OutputTokens + estimatedInput + outputCap > settings.DailyTokenBudget)
            {
                throw new AdminException(429, "Daily AI budget reached", "The daily AI token budget has been used or reserved by running requests. It resets at 00:00 UTC.");
            }

            db.AiUsageRecords.Add(record);
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            ReservationGate.Release();
        }

        try
        {
            var result = await ai.CompleteAsync(request with { MaxOutputTokens = outputCap }, cancellationToken);
            record.Succeeded = true;
            record.ErrorCode = null;
            record.Provider = result.Provider;
            record.Model = result.Model;
            record.InputTokens = result.InputTokens;
            record.OutputTokens = result.OutputTokens;
            await db.SaveChangesAsync(CancellationToken.None);
            return (result, record.Id);
        }
        catch (Exception exception)
        {
            var code = exception is AiException known ? known.Code : "unexpected";
            record.ErrorCode = code;
            record.InputTokens = 0;
            record.OutputTokens = 0;
            await db.SaveChangesAsync(CancellationToken.None);
            logger.LogWarning("AI call {Purpose} failed for {SubjectId}: {Code}", request.Purpose, subjectId, code);
            if (exception is AiException retryable)
            {
                throw new AdminException(retryable.Retryable ? 503 : 502, "AI request failed", retryable.Message);
            }

            throw;
        }
    }

    public async Task<AiUsageSummaryDto> GetUsageTodayAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = now.UtcDateTime.Date;
        var tomorrow = today.AddDays(1);
        var staleBefore = now - ReservationLifetime;
        var rows = await db.AiUsageRecords.AsNoTracking()
            .Where(record => record.CreatedAt >= today && record.CreatedAt < tomorrow)
            .Select(record => new { record.InputTokens, record.OutputTokens, record.ErrorCode, record.CreatedAt })
            .ToListAsync(cancellationToken);
        // A reservation counts while its call may still be running; one older than ten minutes is a crashed request and is ignored.
        var counted = rows.Where(row => row.ErrorCode != PendingCode || row.CreatedAt >= staleBefore).ToList();
        return new AiUsageSummaryDto(DateOnly.FromDateTime(today), counted.Count, counted.Sum(row => (long)row.InputTokens), counted.Sum(row => (long)row.OutputTokens), options.Value.DailyTokenBudget);
    }
}
