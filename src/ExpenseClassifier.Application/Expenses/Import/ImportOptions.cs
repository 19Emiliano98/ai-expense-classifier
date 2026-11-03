using System.ComponentModel.DataAnnotations;

namespace ExpenseClassifier.Application.Expenses.Import;

public sealed class ImportOptions
{
    public const string SectionName = "Import";

    public const long DefaultMaxFileSizeBytes = 5 * 1024 * 1024;

    [Range(1, long.MaxValue)]
    public long MaxFileSizeBytes { get; init; } = DefaultMaxFileSizeBytes;
}
