using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Application.Expenses;

public sealed record ExpenseDto(
    Guid Id,
    DateOnly Date,
    string Description,
    decimal Amount,
    string Category,
    ClassificationSource ClassificationSource,
    DateTimeOffset ImportedAt)
{
    public static ExpenseDto From(Expense expense) => new(
        expense.Id,
        expense.Date,
        expense.Description,
        expense.Amount,
        expense.Category.Name,
        expense.ClassificationSource,
        expense.ImportedAt);
}
