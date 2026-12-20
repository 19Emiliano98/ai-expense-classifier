using ExpenseClassifier.Web.Api.Models;

namespace ExpenseClassifier.Web.Tests.TestData;

internal static class WebTestData
{
    public static readonly IReadOnlyList<Category> Categories =
    [
        new(1, "Food"),
        new(2, "Transport"),
        new(5, "Health"),
        new(6, "Shopping"),
        new(8, "Uncategorized"),
    ];

    public static Expense Expense(
        string description = "Weekly groceries",
        string category = "Food",
        ClassificationSource source = ClassificationSource.Ai,
        decimal amount = 54.20m) =>
        new(Guid.NewGuid(), new DateOnly(2026, 9, 1), description, amount, category, source, DateTimeOffset.UnixEpoch);

    public static PagedResult<Expense> Page(params Expense[] expenses) =>
        new(expenses, 1, 15, expenses.Length, 1, false);
}
