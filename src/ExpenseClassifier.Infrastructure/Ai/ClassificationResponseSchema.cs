using System.Text.Json;
using System.Text.Json.Nodes;
using ExpenseClassifier.Application.Abstractions.Classification;
using Microsoft.Extensions.AI;

namespace ExpenseClassifier.Infrastructure.Ai;

internal static class ClassificationResponseSchema
{
    private const string SchemaName = "expense_classifications";
    private const string SchemaDescription = "One category for every expense in the batch.";

    public static ChatResponseFormat For(IReadOnlyCollection<ExpenseToClassify> expenses, IReadOnlyCollection<string> categories)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["classifications"] = new JsonObject
                {
                    ["type"] = "array",
                    ["minItems"] = expenses.Count,
                    ["maxItems"] = expenses.Count,
                    ["items"] = ItemSchema(expenses, categories),
                },
            },
            ["required"] = new JsonArray("classifications"),
            ["additionalProperties"] = false,
        };

        return ChatResponseFormat.ForJsonSchema(JsonSerializer.SerializeToElement(schema), SchemaName, SchemaDescription);
    }

    private static JsonObject ItemSchema(IReadOnlyCollection<ExpenseToClassify> expenses, IReadOnlyCollection<string> categories) =>
        new()
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["id"] = new JsonObject { ["type"] = "integer", ["enum"] = ToJsonArray(expenses.Select(expense => expense.Id)) },
                ["category"] = new JsonObject { ["type"] = "string", ["enum"] = ToJsonArray(categories) },
            },
            ["required"] = new JsonArray("id", "category"),
            ["additionalProperties"] = false,
        };

    private static JsonArray ToJsonArray<T>(IEnumerable<T> values) =>
        [.. values.Select(value => JsonValue.Create(value))];
}
