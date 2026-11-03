using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Validation;

namespace ExpenseClassifier.Application.Expenses.Summary;

public sealed class GetExpenseSummaryUseCase(IExpenseRepository expenseRepository)
{
    public async Task<ExpenseSummaryDto> ExecuteAsync(ExpenseFilter filter, CancellationToken cancellationToken)
    {
        filter.Validate(new ValidationErrorCollector()).ThrowIfAny();

        var totals = await expenseRepository.GetTotalsByCategoryAsync(filter, cancellationToken);

        return ExpenseSummaryCalculator.Calculate(totals);
    }
}
