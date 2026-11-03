using ExpenseClassifier.Domain.Categories;

namespace ExpenseClassifier.Application.Expenses;

internal sealed class CategoryCatalog
{
    private readonly IReadOnlyList<Category> _categories;

    public CategoryCatalog(IReadOnlyList<Category> categories)
    {
        _categories = categories;
        Uncategorized = categories.FirstOrDefault(category => category.IsUncategorized)
            ?? throw new InvalidOperationException($"The '{DefaultCategories.Uncategorized}' category is not configured.");
    }

    public Category Uncategorized { get; }

    public IReadOnlyList<string> Names => [.. _categories.Select(category => category.Name)];

    public IReadOnlyList<string> AssignableNames =>
        [.. _categories.Where(category => !category.IsUncategorized).Select(category => category.Name)];

    public Category? Find(string name) => _categories.FirstOrDefault(category => category.HasName(name));
}
