namespace ExpenseClassifier.Infrastructure.Excel;

internal static class ExcelDefaultFormats
{
    public const string Date = "yyyy-mm-dd";
    public const string DateTime = "yyyy-mm-dd hh:mm";
    public const string Decimal = "#,##0.00";

    public static string? For(Type propertyType)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        return type switch
        {
            _ when type == typeof(DateOnly) => Date,
            _ when type == typeof(System.DateTime) || type == typeof(DateTimeOffset) => DateTime,
            _ when type == typeof(decimal) || type == typeof(double) || type == typeof(float) => Decimal,
            _ => null,
        };
    }
}
