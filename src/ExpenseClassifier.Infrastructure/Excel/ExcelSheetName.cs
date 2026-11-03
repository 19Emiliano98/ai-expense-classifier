using ClosedXML.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal static class ExcelSheetName
{
    public const int MaxLength = 31;

    private const string Fallback = "Sheet";

    private static readonly char[] InvalidCharacters = [':', '\\', '/', '?', '*', '[', ']'];

    public static string CreateUnique(IXLWorksheets worksheets, string requestedName)
    {
        var baseName = Sanitize(requestedName);
        var candidate = baseName;

        for (var suffix = 2; worksheets.Contains(candidate); suffix++)
        {
            candidate = AppendSuffix(baseName, suffix);
        }

        return candidate;
    }

    public static string Sanitize(string name)
    {
        var cleaned = new string([.. name.Where(character => !InvalidCharacters.Contains(character))]).Trim().Trim('\'');

        return string.IsNullOrWhiteSpace(cleaned) ? Fallback : Truncate(cleaned, MaxLength);
    }

    private static string AppendSuffix(string baseName, int suffix)
    {
        var suffixText = $" ({suffix})";
        return Truncate(baseName, MaxLength - suffixText.Length) + suffixText;
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
