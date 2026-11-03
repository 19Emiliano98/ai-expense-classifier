namespace ExpenseClassifier.Application.Expenses.Summary;

public sealed record ExpenseSummaryDto(decimal TotalAmount, int ExpenseCount, IReadOnlyList<CategorySummaryDto> Categories);

public sealed record CategorySummaryDto(string Category, int ExpenseCount, decimal TotalAmount, decimal Share);
