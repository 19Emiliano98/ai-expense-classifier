using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CsvHelper;
using ExpenseClassifier.Application.Abstractions.Import;

namespace ExpenseClassifier.Infrastructure.Import;

internal sealed record CsvExpenseRow(int RowNumber, string? Date, string? Description, string? Amount)
{
    public static IReadOnlyList<string> SupportedDateFormats { get; } = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"];

    public static CsvExpenseRow Read(CsvReader csv) =>
        new(
            csv.Parser.Row,
            ReadField(csv, CsvExpenseColumns.Date),
            ReadField(csv, CsvExpenseColumns.Description),
            ReadField(csv, CsvExpenseColumns.Amount));

    public bool TryParse([NotNullWhen(true)] out ParsedExpense? expense, out IReadOnlyList<string> errors)
    {
        var problems = new List<string>();

        var date = ParseDate(problems);
        var description = ParseDescription(problems);
        var amount = ParseAmount(problems);

        errors = problems;
        expense = problems.Count == 0 ? new ParsedExpense(RowNumber, date, description, amount) : null;

        return expense is not null;
    }

    private static string? ReadField(CsvReader csv, string column) =>
        csv.GetField(column)?.Trim();

    private DateOnly ParseDate(List<string> problems)
    {
        if (string.IsNullOrEmpty(Date))
        {
            problems.Add($"{CsvExpenseColumns.Date} is required.");
            return default;
        }

        if (DateOnly.TryParseExact(Date, [.. SupportedDateFormats], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        problems.Add($"{CsvExpenseColumns.Date} '{Date}' is not a valid date. Supported formats: {string.Join(", ", SupportedDateFormats)}.");
        return default;
    }

    private string ParseDescription(List<string> problems)
    {
        if (string.IsNullOrEmpty(Description))
        {
            problems.Add($"{CsvExpenseColumns.Description} is required.");
            return string.Empty;
        }

        return Description;
    }

    private decimal ParseAmount(List<string> problems)
    {
        if (string.IsNullOrEmpty(Amount))
        {
            problems.Add($"{CsvExpenseColumns.Amount} is required.");
            return default;
        }

        if (decimal.TryParse(Amount, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.InvariantCulture, out var amount))
        {
            return amount;
        }

        problems.Add($"{CsvExpenseColumns.Amount} '{Amount}' is not a valid number. Use '.' as decimal separator.");
        return default;
    }
}
