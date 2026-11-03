using ExpenseClassifier.Domain.Categories;

namespace ExpenseClassifier.UnitTests.TestData;

internal static class TestCategories
{
    public static IReadOnlyList<Category> All => DefaultCategories.All;

    public static Category Food => Get(DefaultCategories.Food);

    public static Category Transport => Get(DefaultCategories.Transport);

    public static Category Health => Get(DefaultCategories.Health);

    public static Category Uncategorized => Get(DefaultCategories.Uncategorized);

    private static Category Get(string name) => DefaultCategories.All.Single(category => category.Name == name);
}
