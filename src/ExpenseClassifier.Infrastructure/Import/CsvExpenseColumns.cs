namespace ExpenseClassifier.Infrastructure.Import;

internal static class CsvExpenseColumns
{
    public const string Date = "Date";
    public const string Description = "Description";
    public const string Amount = "Amount";

    public static IReadOnlyList<string> Required { get; } = [Date, Description, Amount];
}
