namespace ExpenseClassifier.Infrastructure.Ai;

internal sealed record ClassificationResponse(IReadOnlyList<ClassificationResponseItem>? Classifications);

internal sealed record ClassificationResponseItem(int Id, string? Category);
