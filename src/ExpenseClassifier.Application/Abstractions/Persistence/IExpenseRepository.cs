using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Application.Abstractions.Persistence;

public interface IExpenseRepository
{
    Task AddRangeAsync(IEnumerable<Expense> expenses, CancellationToken cancellationToken);

    Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Expense>> GetPageAsync(ExpenseFilter filter, int page, int pageSize, CancellationToken cancellationToken);

    Task<IReadOnlyList<Expense>> ListAsync(ExpenseFilter filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryTotal>> GetTotalsByCategoryAsync(ExpenseFilter filter, CancellationToken cancellationToken);
}
