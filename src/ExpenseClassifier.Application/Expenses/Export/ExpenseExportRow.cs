using ExpenseClassifier.Application.Abstractions.Excel;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Application.Expenses.Export;

[ExcelSheet("Expenses")]
public sealed record ExpenseExportRow
{
    [ExcelIgnore]
    public required Guid Id { get; init; }

    [ExcelColumn("Date", Order = 1, Format = "yyyy-mm-dd", Width = 12)]
    public required DateOnly Date { get; init; }

    [ExcelColumn("Description", Order = 2, Width = 45)]
    public required string Description { get; init; }

    [ExcelColumn("Category", Order = 3, Width = 16)]
    public required string Category { get; init; }

    [ExcelColumn("Amount", Order = 4, Format = "#,##0.00", Width = 14, Aggregate = ExcelAggregate.Sum)]
    public required decimal Amount { get; init; }

    [ExcelColumn("Classified By", Order = 5, Width = 14)]
    public required ClassificationSource ClassifiedBy { get; init; }

    [ExcelColumn("Imported At (UTC)", Order = 6, Format = "yyyy-mm-dd hh:mm", Width = 18)]
    public required DateTimeOffset ImportedAt { get; init; }

    public static ExpenseExportRow From(Expense expense) => new()
    {
        Id = expense.Id,
        Date = expense.Date,
        Description = expense.Description,
        Category = expense.Category.Name,
        Amount = expense.Amount,
        ClassifiedBy = expense.ClassificationSource,
        ImportedAt = expense.ImportedAt,
    };
}
