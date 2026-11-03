namespace ExpenseClassifier.Application.Abstractions.Import;

public sealed record ExpenseFileParseResult(IReadOnlyList<ParsedExpense> Expenses, IReadOnlyList<ImportRowError> Errors)
{
    public int TotalRows => Expenses.Count + Errors.Count;
}

public sealed record ParsedExpense(int RowNumber, DateOnly Date, string Description, decimal Amount);

public sealed record ImportRowError(int RowNumber, IReadOnlyList<string> Errors);
