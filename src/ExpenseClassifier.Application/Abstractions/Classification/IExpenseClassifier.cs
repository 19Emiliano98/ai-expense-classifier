namespace ExpenseClassifier.Application.Abstractions.Classification;

public interface IExpenseClassifier
{
    Task<IReadOnlyList<ExpenseClassification>> ClassifyAsync(
        IReadOnlyList<ExpenseToClassify> expenses,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken);
}
