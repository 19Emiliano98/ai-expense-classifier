using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.UnitTests.TestData;

internal static class TestExpenses
{
    public static readonly DateTimeOffset Now = new(2026, 10, 10, 12, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly Yesterday = new(2026, 10, 9);

    public static Expense Create(
        string description = "Coffee at Starbucks",
        decimal amount = 4.50m,
        Category? category = null,
        DateOnly? date = null) =>
        Expense.Create(
            date ?? Yesterday,
            description,
            amount,
            category ?? TestCategories.Uncategorized,
            ClassificationSource.Fallback,
            Now);
}
