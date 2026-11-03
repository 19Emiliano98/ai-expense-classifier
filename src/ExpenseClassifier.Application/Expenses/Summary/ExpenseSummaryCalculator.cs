using ExpenseClassifier.Application.Abstractions.Persistence;

namespace ExpenseClassifier.Application.Expenses.Summary;

internal static class ExpenseSummaryCalculator
{
    private const int ShareDecimals = 4;

    public static ExpenseSummaryDto Calculate(IReadOnlyList<CategoryTotal> totals)
    {
        var grandTotal = totals.Sum(total => total.TotalAmount);

        var categories = totals
            .OrderByDescending(total => total.TotalAmount)
            .ThenBy(total => total.Category, StringComparer.OrdinalIgnoreCase)
            .Select(total => ToCategorySummary(total, grandTotal))
            .ToList();

        return new ExpenseSummaryDto(grandTotal, totals.Sum(total => total.ExpenseCount), categories);
    }

    private static CategorySummaryDto ToCategorySummary(CategoryTotal total, decimal grandTotal) =>
        new(total.Category, total.ExpenseCount, total.TotalAmount, CalculateShare(total.TotalAmount, grandTotal));

    private static decimal CalculateShare(decimal amount, decimal grandTotal) =>
        grandTotal == 0 ? 0 : decimal.Round(amount / grandTotal, ShareDecimals, MidpointRounding.AwayFromZero);
}
