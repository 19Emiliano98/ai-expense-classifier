namespace ExpenseClassifier.Web.Api.Models;

public enum ClassificationSource
{
    Ai = 1,
    Fallback = 2,
    Manual = 3,
}

public sealed record Expense(
    Guid Id,
    DateOnly Date,
    string Description,
    decimal Amount,
    string Category,
    ClassificationSource ClassificationSource,
    DateTimeOffset ImportedAt);

public sealed record ImportRowError(int RowNumber, IReadOnlyList<string> Errors);

public sealed record ImportResult(
    int TotalRows,
    int ImportedCount,
    int FailedCount,
    int ClassifiedByAiCount,
    int UncategorizedCount,
    IReadOnlyList<ImportRowError> FailedRows,
    IReadOnlyList<Expense> Expenses);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNextPage);

public sealed record CategorySummary(string Category, int ExpenseCount, decimal TotalAmount, decimal Share);

public sealed record ExpenseSummary(decimal TotalAmount, int ExpenseCount, IReadOnlyList<CategorySummary> Categories);

public sealed record Category(int Id, string Name);

public sealed record ExportedFile(byte[] Content, string FileName, string ContentType);
