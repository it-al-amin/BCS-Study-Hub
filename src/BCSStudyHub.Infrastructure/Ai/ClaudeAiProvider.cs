using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using BCSStudyHub.Application.Ai;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Infrastructure.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>Claude model id. Change it here, not in code.</summary>
    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Hard cap on tokens in one reply.</summary>
    public int MaxOutputTokens { get; set; } = 3000;

    /// <summary>Input + output tokens allowed per UTC day across all calls. Calls are refused once it is reached.</summary>
    public long DailyTokenBudget { get; set; } = 300_000;

    /// <summary>Characters of content text sent to the model per item.</summary>
    public int MaxContentChars { get; set; } = 6000;

    /// <summary>How many topics from the syllabus are offered to the model as candidates.</summary>
    public int MaxCandidateTopics { get; set; } = 400;
}

/// <summary>
/// Claude behind <see cref="IAiProvider"/>. The key is read only from the ANTHROPIC_API_KEY environment variable by the SDK
/// (or a signed-in `ant auth login` profile); it is never put in configuration files, logs or error messages.
/// Transient failures are retried by the SDK (two retries with backoff); this class only maps what remains to <see cref="AiException"/>.
/// </summary>
public sealed class ClaudeAiProvider(IOptions<AiOptions> options) : IAiProvider
{
    private readonly object gate = new();
    private AnthropicClient? client;

    public string Name => "Claude";
    public string Model => options.Value.Model;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"));

    public async Task<AiResult> CompleteAsync(AiRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new AiException("not_configured", "The AI provider is not configured. Set the ANTHROPIC_API_KEY environment variable on the server.");
        }

        try
        {
            var response = await GetClient().Messages.Create(new MessageCreateParams
            {
                Model = Model,
                MaxTokens = Math.Min(request.MaxOutputTokens, options.Value.MaxOutputTokens),
                System = request.System,
                OutputConfig = new OutputConfig { Effort = Effort.Low },
                Messages = [BuildMessage(request)],
            }, cancellationToken);

            if (response.StopReason == "refusal")
            {
                throw new AiException("refused", "The model declined this request.");
            }

            if (response.StopReason == "max_tokens")
            {
                throw new AiException("truncated", "The model reply was cut off at the token limit.");
            }

            var text = string.Concat(response.Content.Select(block => block.Value).OfType<TextBlock>().Select(block => block.Text));
            return new AiResult(text, Name, Model, (int)response.Usage.InputTokens, (int)response.Usage.OutputTokens);
        }
        catch (AiException)
        {
            throw;
        }
        catch (AnthropicRateLimitException)
        {
            throw new AiException("rate_limited", "The AI provider is rate limiting requests. Try again later.", retryable: true);
        }
        catch (Anthropic5xxException)
        {
            throw new AiException("provider_unavailable", "The AI provider is temporarily unavailable.", retryable: true);
        }
        catch (AnthropicApiException exception)
        {
            // Status only: the exception body can echo request details, so it is not copied anywhere.
            throw new AiException("provider_error", $"The AI provider rejected the request (HTTP {(int)exception.StatusCode}).");
        }
        catch (HttpRequestException)
        {
            throw new AiException("network_error", "The AI provider could not be reached.", retryable: true);
        }
    }

    private static UserMessageParam BuildMessage(AiRequest request) =>
        request.PdfDocument is null
            ? new UserMessageParam { Content = request.User }
            : new UserMessageParam
            {
                Content = new List<ContentBlockParam>
                {
                    new DocumentBlockParam { Source = new Base64PdfSource { Data = Convert.ToBase64String(request.PdfDocument) } },
                    new TextBlockParam { Text = request.User },
                },
            };

    private AnthropicClient GetClient()
    {
        lock (gate)
        {
            return client ??= new AnthropicClient();
        }
    }
}
