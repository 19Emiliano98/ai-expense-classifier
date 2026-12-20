namespace ExpenseClassifier.Web.Components;

public static class CategoryStyle
{
    private const string Fallback = "category-other";

    private static readonly Dictionary<string, string> CssClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Food"] = "category-food",
        ["Transport"] = "category-transport",
        ["Services"] = "category-services",
        ["Entertainment"] = "category-entertainment",
        ["Health"] = "category-health",
        ["Shopping"] = "category-shopping",
        ["Other"] = "category-other",
        ["Uncategorized"] = "category-uncategorized",
    };

    public static string CssClassFor(string category) => CssClasses.GetValueOrDefault(category, Fallback);
}
