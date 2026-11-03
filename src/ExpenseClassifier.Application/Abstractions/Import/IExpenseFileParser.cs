namespace ExpenseClassifier.Application.Abstractions.Import;

public interface IExpenseFileParser
{
    Task<ExpenseFileParseResult> ParseAsync(Stream content, CancellationToken cancellationToken);
}
