namespace ExpenseClassifier.Domain.Categories;

public static class DefaultCategories
{
    public const string Food = "Food";
    public const string Transport = "Transport";
    public const string Services = "Services";
    public const string Entertainment = "Entertainment";
    public const string Health = "Health";
    public const string Shopping = "Shopping";
    public const string Other = "Other";
    public const string Uncategorized = "Uncategorized";

    public static IReadOnlyList<Category> All { get; } =
    [
        new(1, Food),
        new(2, Transport),
        new(3, Services),
        new(4, Entertainment),
        new(5, Health),
        new(6, Shopping),
        new(7, Other),
        new(8, Uncategorized),
    ];
}
