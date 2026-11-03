using System.Text.Json;
using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Domain.Categories;
using Microsoft.Extensions.AI;

namespace ExpenseClassifier.Infrastructure.Ai;

internal static class ClassificationPrompt
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<ChatMessage> Build(IReadOnlyCollection<ExpenseToClassify> expenses, IReadOnlyCollection<string> categories) =>
    [
        new(ChatRole.System, BuildInstructions(categories)),
        new(ChatRole.User, SerializeExpenses(expenses)),
    ];

    private static string BuildInstructions(IReadOnlyCollection<string> categories) =>
        $$"""
        You are a financial assistant that classifies personal expenses.
        Assign exactly one category to every expense using only these categories: {{string.Join(", ", categories)}}.
        Use "{{DefaultCategories.Other}}" when no other category fits.
        Respond only with JSON using this exact shape and include every expense id exactly once:
        {"classifications":[{"id":0,"category":"Food"}]}
        """;

    private static string SerializeExpenses(IReadOnlyCollection<ExpenseToClassify> expenses) =>
        JsonSerializer.Serialize(
            expenses.Select(expense => new { expense.Id, expense.Description, expense.Amount }),
            SerializerOptions);
}
