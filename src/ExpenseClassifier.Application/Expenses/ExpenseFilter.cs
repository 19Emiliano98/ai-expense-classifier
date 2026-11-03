using ExpenseClassifier.Application.Common.Validation;

namespace ExpenseClassifier.Application.Expenses;

public sealed record ExpenseFilter(string? Category = null, DateOnly? From = null, DateOnly? To = null)
{
    public static ExpenseFilter None { get; } = new();

    public bool HasCategory => !string.IsNullOrWhiteSpace(Category);

    internal ValidationErrorCollector Validate(ValidationErrorCollector errors) =>
        errors.AddIf(From > To, nameof(From), "'From' must be earlier than or equal to 'To'.");
}
