using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.UnitTests.Infrastructure.Excel;

public enum PaymentMethod
{
    Cash,
    CreditCard,
}

[ExcelSheet("Purchases")]
public sealed record DecoratedRow
{
    [ExcelColumn("Amount ($)", Order = 2, Format = "0.000", Width = 15, Aggregate = ExcelAggregate.Sum)]
    public decimal Amount { get; init; }

    [ExcelColumn("Purchase Date", Order = 1, Width = 14)]
    public DateOnly Date { get; init; }

    [ExcelIgnore]
    public string InternalCode { get; init; } = string.Empty;

    [ExcelColumn("Paid With", Order = 3)]
    public PaymentMethod Method { get; init; }

    [ExcelColumn("Notes", Order = 4)]
    public string? Notes { get; init; }
}

public sealed record PlainRow(string ProductName, int UnitsSold, double UnitPrice, DateTime SoldAt);

public sealed class RowWithoutProperties;
