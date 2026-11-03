namespace ExpenseClassifier.Application.Abstractions.Classification;

public sealed record ExpenseToClassify(int Id, string Description, decimal Amount);

public sealed record ExpenseClassification(int Id, string Category, bool IsFallback)
{
    public static ExpenseClassification Classified(int id, string category) => new(id, category, IsFallback: false);

    public static ExpenseClassification Fallback(int id, string fallbackCategory) => new(id, fallbackCategory, IsFallback: true);
}
