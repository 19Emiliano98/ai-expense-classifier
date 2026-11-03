using ExpenseClassifier.Domain.Common;

namespace ExpenseClassifier.Domain.Categories;

public sealed class Category
{
    public const int MaxNameLength = 50;

    public Category(int id, string name)
    {
        Id = id;
        Name = ValidateName(name);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public bool IsUncategorized => HasName(DefaultCategories.Uncategorized);

    public bool HasName(string name) => string.Equals(Name, name?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Category name is required.");
        }

        var trimmedName = name.Trim();

        return trimmedName.Length <= MaxNameLength
            ? trimmedName
            : throw new DomainException($"Category name cannot exceed {MaxNameLength} characters.");
    }
}
