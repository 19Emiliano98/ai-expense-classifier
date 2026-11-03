using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal sealed record ExcelColumn<T>(
    string Header,
    string? Format,
    double Width,
    ExcelAggregate Aggregate,
    Func<T, object?> GetValue)
{
    public bool HasFixedWidth => Width > 0;

    public bool HasAggregate => Aggregate != ExcelAggregate.None;
}
