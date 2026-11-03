using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Common;

namespace ExpenseClassifier.Domain.Expenses;

public sealed class Expense
{
    public const int MaxDescriptionLength = 250;

    private Expense(
        Guid id,
        DateOnly date,
        string description,
        decimal amount,
        int categoryId,
        ClassificationSource classificationSource,
        DateTimeOffset importedAt)
    {
        Id = id;
        Date = date;
        Description = description;
        Amount = amount;
        CategoryId = categoryId;
        ClassificationSource = classificationSource;
        ImportedAt = importedAt;
    }

    public Guid Id { get; private set; }

    public DateOnly Date { get; private set; }

    public string Description { get; private set; }

    public decimal Amount { get; private set; }

    public int CategoryId { get; private set; }

    public Category Category { get; private set; } = null!;

    public ClassificationSource ClassificationSource { get; private set; }

    public DateTimeOffset ImportedAt { get; private set; }

    public static Expense Create(
        DateOnly date,
        string description,
        decimal amount,
        Category category,
        ClassificationSource classificationSource,
        DateTimeOffset importedAt)
    {
        EnsureNotInTheFuture(date, importedAt);

        return new Expense(
            Guid.CreateVersion7(importedAt),
            date,
            ValidateDescription(description),
            ValidateAmount(amount),
            category.Id,
            classificationSource,
            importedAt)
        {
            Category = category,
        };
    }

    public bool IsManuallyClassified => ClassificationSource == ClassificationSource.Manual;

    public void ApplyAiClassification(Category category)
    {
        if (IsManuallyClassified)
        {
            throw new DomainException("An AI classification cannot override a manual classification.");
        }

        AssignCategory(category, ClassificationSource.Ai);
    }

    public void ChangeCategory(Category category) => AssignCategory(category, ClassificationSource.Manual);

    private void AssignCategory(Category category, ClassificationSource source)
    {
        Category = category;
        CategoryId = category.Id;
        ClassificationSource = source;
    }

    private static void EnsureNotInTheFuture(DateOnly date, DateTimeOffset importedAt)
    {
        if (date > DateOnly.FromDateTime(importedAt.UtcDateTime))
        {
            throw new DomainException("Expense date cannot be in the future.");
        }
    }

    private static string ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Expense description is required.");
        }

        var trimmedDescription = description.Trim();

        return trimmedDescription.Length <= MaxDescriptionLength
            ? trimmedDescription
            : throw new DomainException($"Expense description cannot exceed {MaxDescriptionLength} characters.");
    }

    private static decimal ValidateAmount(decimal amount) =>
        amount > 0
            ? decimal.Round(amount, 2, MidpointRounding.AwayFromZero)
            : throw new DomainException("Expense amount must be greater than zero.");
}
