using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Application.Common.Exceptions;

namespace ExpenseClassifier.Infrastructure.Import;

internal sealed class CsvExpenseFileParser : IExpenseFileParser
{
    private static readonly CsvConfiguration Configuration = new(CultureInfo.InvariantCulture)
    {
        DetectDelimiter = true,
        TrimOptions = TrimOptions.Trim,
        PrepareHeaderForMatch = args => args.Header.Trim().ToUpperInvariant(),
        MissingFieldFound = null,
        BadDataFound = null,
    };

    public async Task<ExpenseFileParseResult> ParseAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content, leaveOpen: true);
        using var csv = new CsvReader(reader, Configuration);

        try
        {
            await ReadHeaderAsync(csv);
            return await ReadRowsAsync(csv, cancellationToken);
        }
        catch (CsvHelperException exception)
        {
            throw new InvalidImportFileException($"The file is not a valid CSV document: {exception.Message}");
        }
    }

    private static async Task ReadHeaderAsync(CsvReader csv)
    {
        if (!await csv.ReadAsync())
        {
            throw new InvalidImportFileException("The file is empty.");
        }

        csv.ReadHeader();
        EnsureRequiredColumns(csv.HeaderRecord ?? []);
    }

    private static void EnsureRequiredColumns(string[] header)
    {
        var presentColumns = header.Select(column => column.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingColumns = CsvExpenseColumns.Required.Where(column => !presentColumns.Contains(column)).ToList();

        if (missingColumns.Count > 0)
        {
            throw new InvalidImportFileException(
                $"Missing required columns: {string.Join(", ", missingColumns)}. Expected columns: {string.Join(", ", CsvExpenseColumns.Required)}.");
        }
    }

    private static async Task<ExpenseFileParseResult> ReadRowsAsync(CsvReader csv, CancellationToken cancellationToken)
    {
        var expenses = new List<ParsedExpense>();
        var errors = new List<ImportRowError>();

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var row = CsvExpenseRow.Read(csv);

            if (row.TryParse(out var expense, out var rowErrors))
            {
                expenses.Add(expense);
            }
            else
            {
                errors.Add(new ImportRowError(row.RowNumber, rowErrors));
            }
        }

        return expenses.Count + errors.Count > 0
            ? new ExpenseFileParseResult(expenses, errors)
            : throw new InvalidImportFileException("The file does not contain any expense rows.");
    }
}
