using System.Text.Json;
using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Domain.Categories;

namespace ExpenseClassifier.Infrastructure.Ai;

internal static class ClassificationResponseParser
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static ClassificationParseResult Parse(
        string? responseText,
        IReadOnlyCollection<ExpenseToClassify> expenses,
        IReadOnlyCollection<string> categories)
    {
        var response = Deserialize(ExtractJsonObject(responseText));
        var itemsById = IndexById(response.Classifications!);
        var issues = new List<string>();

        var classifications = expenses
            .Select(expense => Resolve(expense.Id, itemsById.GetValueOrDefault(expense.Id), categories, issues))
            .ToList();

        return new ClassificationParseResult(classifications, issues);
    }

    private static string ExtractJsonObject(string? responseText)
    {
        var start = responseText?.IndexOf('{', StringComparison.Ordinal) ?? -1;
        var end = responseText?.LastIndexOf('}') ?? -1;

        return start >= 0 && end > start
            ? responseText![start..(end + 1)]
            : throw new InvalidClassificationResponseException("The model response does not contain a JSON object.");
    }

    private static ClassificationResponse Deserialize(string json)
    {
        try
        {
            var response = JsonSerializer.Deserialize<ClassificationResponse>(json, SerializerOptions);

            return response?.Classifications is not null
                ? response
                : throw new InvalidClassificationResponseException("The model response does not contain a 'classifications' array.");
        }
        catch (JsonException exception)
        {
            throw new InvalidClassificationResponseException("The model response is not valid JSON.", exception);
        }
    }

    private static Dictionary<int, ClassificationResponseItem> IndexById(IReadOnlyList<ClassificationResponseItem> items) =>
        items
            .Where(item => item is not null)
            .GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());

    private static ExpenseClassification Resolve(
        int expenseId,
        ClassificationResponseItem? item,
        IReadOnlyCollection<string> categories,
        List<string> issues)
    {
        if (item is null)
        {
            issues.Add($"Expense {expenseId} is missing from the model response.");
            return ExpenseClassification.Fallback(expenseId, DefaultCategories.Uncategorized);
        }

        var category = categories.FirstOrDefault(name => string.Equals(name, item.Category?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (category is null)
        {
            issues.Add($"Expense {expenseId} was assigned the unknown category '{item.Category}'.");
            return ExpenseClassification.Fallback(expenseId, DefaultCategories.Uncategorized);
        }

        return ExpenseClassification.Classified(expenseId, category);
    }
}

internal sealed record ClassificationParseResult(IReadOnlyList<ExpenseClassification> Classifications, IReadOnlyList<string> Issues);
