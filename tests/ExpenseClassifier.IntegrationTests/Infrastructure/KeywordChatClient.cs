using System.Text.Json;
using Microsoft.Extensions.AI;

namespace ExpenseClassifier.IntegrationTests.Infrastructure;

public sealed class KeywordChatClient : IChatClient
{
    private static readonly (string Category, string[] Keywords)[] Rules =
    [
        ("Food", ["groceries", "supermarket", "lunch", "dinner", "coffee", "bakery", "pizza"]),
        ("Transport", ["uber", "taxi", "metro", "train", "gas station", "parking"]),
        ("Services", ["bill", "internet", "insurance"]),
        ("Entertainment", ["netflix", "spotify", "cinema", "concert", "video game"]),
        ("Health", ["pharmacy", "dentist", "doctor", "gym"]),
        ("Shopping", ["amazon", "zara", "shoes", "gift"]),
    ];

    public bool IsUnavailable { get; set; }

    public int RequestCount { get; private set; }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        RequestCount++;

        if (IsUnavailable)
        {
            throw new HttpRequestException("The AI provider is unavailable.");
        }

        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, Classify(messages.Last().Text))));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Reset()
    {
        IsUnavailable = false;
        RequestCount = 0;
    }

    public void Dispose()
    {
    }

    public static string CategoryFor(string description) =>
        Rules.FirstOrDefault(rule => rule.Keywords.Any(keyword => description.Contains(keyword, StringComparison.OrdinalIgnoreCase))).Category
        ?? "Other";

    private static string Classify(string expensesJson)
    {
        using var expenses = JsonDocument.Parse(expensesJson);

        var classifications = expenses.RootElement
            .EnumerateArray()
            .Select(expense => new
            {
                id = expense.GetProperty("id").GetInt32(),
                category = CategoryFor(expense.GetProperty("description").GetString() ?? string.Empty),
            })
            .ToList();

        return JsonSerializer.Serialize(new { classifications });
    }
}
