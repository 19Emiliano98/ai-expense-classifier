using ExpenseClassifier.Application.Abstractions.Excel;
using ExpenseClassifier.Application.Expenses.Summary;

namespace ExpenseClassifier.Application.Expenses.Export;

[ExcelSheet("Summary")]
public sealed record CategorySummaryExportRow
{
    [ExcelColumn("Category", Order = 1, Width = 18)]
    public required string Category { get; init; }

    [ExcelColumn("Expenses", Order = 2, Format = "0", Width = 12, Aggregate = ExcelAggregate.Sum)]
    public required int ExpenseCount { get; init; }

    [ExcelColumn("Total Amount", Order = 3, Format = "#,##0.00", Width = 16, Aggregate = ExcelAggregate.Sum)]
    public required decimal TotalAmount { get; init; }

    [ExcelColumn("Share", Order = 4, Format = "0.00%", Width = 10, Aggregate = ExcelAggregate.Sum)]
    public required decimal Share { get; init; }

    public static CategorySummaryExportRow From(CategorySummaryDto summary) => new()
    {
        Category = summary.Category,
        ExpenseCount = summary.ExpenseCount,
        TotalAmount = summary.TotalAmount,
        Share = summary.Share,
    };
}
