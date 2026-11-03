using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Models;

namespace ExpenseClassifier.Application.Expenses.Queries;

public sealed class GetExpensesUseCase(IExpenseRepository expenseRepository)
{
    public async Task<PagedResult<ExpenseDto>> ExecuteAsync(GetExpensesQuery query, CancellationToken cancellationToken)
    {
        query.Validate();

        var page = await expenseRepository.GetPageAsync(query.ToFilter(), query.Page, query.PageSize, cancellationToken);

        return page.Map(ExpenseDto.From);
    }
}
