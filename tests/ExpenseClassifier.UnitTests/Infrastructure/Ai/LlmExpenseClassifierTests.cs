using System.Text.Json;
using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Infrastructure.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExpenseClassifier.UnitTests.Infrastructure.Ai;

[TestFixture]
public sealed class LlmExpenseClassifierTests
{
    private static readonly string[] Categories = ["Food", "Transport", "Health", "Other"];

    private static readonly ExpenseToClassify[] Expenses =
    [
        new(0, "McDonald's", 12.30m),
        new(1, "Uber trip downtown", 18.75m),
    ];

    private IChatClient _chatClient = null!;

    [SetUp]
    public void SetUp() => _chatClient = Substitute.For<IChatClient>();

    [TearDown]
    public void TearDown() => _chatClient.Dispose();

    [Test]
    public async Task ClassifyAsync_WithValidJson_ReturnsTheCategoryOfEachExpense()
    {
        GivenModelResponds("""{"classifications":[{"id":0,"category":"food"},{"id":1,"category":"Transport"}]}""");

        var result = await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        Assert.That(result, Is.EqualTo(new[]
        {
            ExpenseClassification.Classified(0, "Food"),
            ExpenseClassification.Classified(1, "Transport"),
        }));
    }

    [Test]
    public async Task ClassifyAsync_WithJsonWrappedInMarkdown_ExtractsTheJsonObject()
    {
        GivenModelResponds(
            """
            Sure! Here is the classification:
            ```json
            {"classifications":[{"id":0,"category":"Food"},{"id":1,"category":"Transport"}]}
            ```
            """);

        var result = await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        Assert.That(result.All(classification => !classification.IsFallback), Is.True);
    }

    [TestCase("I cannot classify these expenses.")]
    [TestCase("{\"classifications\": \"Food\"}")]
    [TestCase("{\"result\":[]}")]
    [TestCase("{ not json }")]
    [TestCase("")]
    public async Task ClassifyAsync_WithInvalidResponse_FallsBackToUncategorized(string responseText)
    {
        GivenModelResponds(responseText);

        var result = await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        AssertAllFallback(result, expectedCount: 2);
    }

    [Test]
    public async Task ClassifyAsync_WithUnknownOrMissingItems_FallsBackOnlyForThoseExpenses()
    {
        var expenses = Expenses.Append(new ExpenseToClassify(2, "Pharmacy", 9.99m)).ToArray();
        GivenModelResponds("""{"classifications":[{"id":0,"category":"Food"},{"id":1,"category":"Travel"},{"id":99,"category":"Food"}]}""");

        var result = await CreateClassifier().ClassifyAsync(expenses, Categories, CancellationToken.None);

        Assert.That(result, Is.EqualTo(new[]
        {
            ExpenseClassification.Classified(0, "Food"),
            ExpenseClassification.Fallback(1, DefaultCategories.Uncategorized),
            ExpenseClassification.Fallback(2, DefaultCategories.Uncategorized),
        }));
    }

    [Test]
    public async Task ClassifyAsync_WhenTheChatClientFails_FallsBackWithoutThrowing()
    {
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ChatResponse>(new HttpRequestException("Connection refused")));

        var result = await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        AssertAllFallback(result, expectedCount: 2);
    }

    [Test]
    public async Task ClassifyAsync_WhenTheModelTimesOut_FallsBackWithoutThrowing()
    {
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
                return new ChatResponse();
            });

        var classifier = CreateClassifier(new AiOptions { RequestTimeout = TimeSpan.FromMilliseconds(50) });
        var result = await classifier.ClassifyAsync(Expenses, Categories, CancellationToken.None);

        AssertAllFallback(result, expectedCount: 2);
    }

    [Test]
    public async Task ClassifyAsync_WhenTheCallerCancels_PropagatesTheCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromCanceled<ChatResponse>(cancellation.Token));

        await Assert.CatchAsync<OperationCanceledException>(() =>
            CreateClassifier().ClassifyAsync(Expenses, Categories, cancellation.Token));
    }

    [Test]
    public async Task ClassifyAsync_SplitsExpensesIntoBatches()
    {
        var expenses = Enumerable.Range(0, 5).Select(id => new ExpenseToClassify(id, $"Expense {id}", 10m)).ToArray();
        GivenModelEchoesCategory("Other");

        var result = await CreateClassifier(new AiOptions { BatchSize = 2 }).ClassifyAsync(expenses, Categories, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Select(classification => classification.Id), Is.EqualTo(new[] { 0, 1, 2, 3, 4 }));
            Assert.That(result.All(classification => classification.Category == "Other"), Is.True);
        }

        await _chatClient.Received(3).GetResponseAsync(
            Arg.Any<IEnumerable<ChatMessage>>(),
            Arg.Any<ChatOptions?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ClassifyAsync_SendsCategoriesAndExpensesInThePrompt()
    {
        GivenModelResponds("""{"classifications":[]}""");

        await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        await _chatClient.Received(1).GetResponseAsync(
            Arg.Is<IEnumerable<ChatMessage>>(messages =>
                messages.First().Role == ChatRole.System
                && messages.First().Text.Contains("Food, Transport, Health, Other")
                && messages.Last().Text.Contains("Uber trip downtown")),
            Arg.Any<ChatOptions?>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ClassifyAsync_ConstrainsTheResponseWithABatchSpecificJsonSchema()
    {
        ChatOptions? sentOptions = null;
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Do<ChatOptions?>(options => sentOptions = options), Arg.Any<CancellationToken>())
            .Returns(new ChatResponse(new ChatMessage(ChatRole.Assistant, """{"classifications":[]}""")));

        await CreateClassifier().ClassifyAsync(Expenses, Categories, CancellationToken.None);

        var format = sentOptions?.ResponseFormat as ChatResponseFormatJson;
        var classifications = format?.Schema?.GetProperty("properties").GetProperty("classifications");
        var item = classifications?.GetProperty("items").GetProperty("properties");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sentOptions?.Temperature, Is.Zero);
            Assert.That(sentOptions?.MaxOutputTokens, Is.EqualTo(64 + (24 * Expenses.Length)));
            Assert.That(classifications?.GetProperty("minItems").GetInt32(), Is.EqualTo(2));
            Assert.That(classifications?.GetProperty("maxItems").GetInt32(), Is.EqualTo(2));
            Assert.That(item?.GetProperty("id").GetProperty("enum").EnumerateArray().Select(id => id.GetInt32()), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(item?.GetProperty("category").GetProperty("enum").EnumerateArray().Select(name => name.GetString()), Is.EqualTo(Categories));
        }
    }

    private LlmExpenseClassifier CreateClassifier(AiOptions? options = null) =>
        new(_chatClient, Options.Create(options ?? new AiOptions()), NullLogger<LlmExpenseClassifier>.Instance);

    private void GivenModelResponds(string text) =>
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(new ChatResponse(new ChatMessage(ChatRole.Assistant, text)));

    private void GivenModelEchoesCategory(string category) =>
        _chatClient
            .GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(call => new ChatResponse(new ChatMessage(ChatRole.Assistant, EchoCategory(call.Arg<IEnumerable<ChatMessage>>(), category))));

    private static string EchoCategory(IEnumerable<ChatMessage> messages, string category)
    {
        using var expenses = JsonDocument.Parse(messages.Last().Text);
        var classifications = expenses.RootElement
            .EnumerateArray()
            .Select(expense => new { id = expense.GetProperty("id").GetInt32(), category });

        return JsonSerializer.Serialize(new { classifications });
    }

    private static void AssertAllFallback(IReadOnlyList<ExpenseClassification> result, int expectedCount)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Has.Count.EqualTo(expectedCount));
            Assert.That(result.All(classification => classification.IsFallback), Is.True);
            Assert.That(result.All(classification => classification.Category == DefaultCategories.Uncategorized), Is.True);
        }
    }
}
