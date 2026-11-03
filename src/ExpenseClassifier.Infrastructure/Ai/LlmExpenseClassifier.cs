using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Domain.Categories;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExpenseClassifier.Infrastructure.Ai;

internal sealed partial class LlmExpenseClassifier(
    IChatClient chatClient,
    IOptions<AiOptions> options,
    ILogger<LlmExpenseClassifier> logger) : IExpenseClassifier
{
    private const int BaseOutputTokens = 64;
    private const int OutputTokensPerExpense = 24;

    public async Task<IReadOnlyList<ExpenseClassification>> ClassifyAsync(
        IReadOnlyList<ExpenseToClassify> expenses,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken)
    {
        var results = new List<ExpenseClassification>(expenses.Count);

        foreach (var batch in expenses.Chunk(options.Value.BatchSize))
        {
            results.AddRange(await ClassifyBatchAsync(batch, categories, cancellationToken));
        }

        return results;
    }

    private async Task<IReadOnlyList<ExpenseClassification>> ClassifyBatchAsync(
        ExpenseToClassify[] batch,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken)
    {
        try
        {
            var responseText = await RequestClassificationAsync(batch, categories, cancellationToken);
            var result = ClassificationResponseParser.Parse(responseText, batch, categories);

            LogIssues(result.Issues);
            return result.Classifications;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogBatchFailed(logger, exception, batch.Length, batch[0].Id);
            return [.. batch.Select(expense => ExpenseClassification.Fallback(expense.Id, DefaultCategories.Uncategorized))];
        }
    }

    private async Task<string> RequestClassificationAsync(
        ExpenseToClassify[] batch,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.RequestTimeout);

        var response = await chatClient.GetResponseAsync(
            ClassificationPrompt.Build(batch, categories),
            CreateChatOptions(batch, categories),
            timeout.Token);

        return response.Text;
    }

    private static ChatOptions CreateChatOptions(ExpenseToClassify[] batch, IReadOnlyCollection<string> categories) =>
        new()
        {
            Temperature = 0,
            MaxOutputTokens = BaseOutputTokens + (OutputTokensPerExpense * batch.Length),
            ResponseFormat = ClassificationResponseSchema.For(batch, categories),
        };

    private void LogIssues(IReadOnlyList<string> issues)
    {
        foreach (var issue in issues)
        {
            LogClassificationIssue(logger, issue);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "AI classification failed for a batch of {BatchSize} expenses starting at {FirstExpenseId}; falling back to Uncategorized")]
    private static partial void LogBatchFailed(ILogger logger, Exception exception, int batchSize, int firstExpenseId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid AI classification: {Issue}")]
    private static partial void LogClassificationIssue(ILogger logger, string issue);
}
