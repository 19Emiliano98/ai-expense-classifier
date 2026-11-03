namespace ExpenseClassifier.Application.Abstractions.Excel;

[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class ExcelColumnAttribute : Attribute
{
    public ExcelColumnAttribute()
    {
    }

    public ExcelColumnAttribute(string header)
    {
        Header = header;
    }

    public string? Header { get; }

    public int Order { get; init; } = int.MaxValue;

    public string? Format { get; init; }

    public double Width { get; init; }

    public ExcelAggregate Aggregate { get; init; } = ExcelAggregate.None;
}
