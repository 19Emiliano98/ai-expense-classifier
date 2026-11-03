namespace ExpenseClassifier.Application.Expenses.Import;

public sealed record ImportExpensesCommand(Stream Content, string FileName, long Length);
