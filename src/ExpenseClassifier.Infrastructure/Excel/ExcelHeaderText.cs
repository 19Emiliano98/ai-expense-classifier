using System.Text.RegularExpressions;

namespace ExpenseClassifier.Infrastructure.Excel;

internal static partial class ExcelHeaderText
{
    public static string FromPropertyName(string propertyName) => WordBoundary().Replace(propertyName, " ");

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
