using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Domain.Expenses;
using Microsoft.EntityFrameworkCore;

namespace ExpenseClassifier.Infrastructure.Persistence.Repositories;

internal sealed class ExpenseRepository(ExpenseDbContext dbContext) : IExpenseRepository
{
    public async Task AddRangeAsync(IEnumerable<Expense> expenses, CancellationToken cancellationToken) =>
        await dbContext.Expenses.AddRangeAsync(expenses, cancellationToken);

    public Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Expenses.FirstOrDefaultAsync(expense => expense.Id == id, cancellationToken);

    public async Task<PagedResult<Expense>> GetPageAsync(
        ExpenseFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = Query(filter);
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await Sort(query)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Expense>(items, page, pageSize, totalCount);
    }

    public async Task<IReadOnlyList<Expense>> ListAsync(ExpenseFilter filter, CancellationToken cancellationToken) =>
        await Sort(Query(filter)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CategoryTotal>> GetTotalsByCategoryAsync(ExpenseFilter filter, CancellationToken cancellationToken) =>
        await Query(filter)
            .GroupBy(expense => expense.Category.Name)
            .Select(group => new CategoryTotal(group.Key, group.Count(), group.Sum(expense => expense.Amount)))
            .ToListAsync(cancellationToken);

    private IQueryable<Expense> Query(ExpenseFilter filter) =>
        dbContext.Expenses.AsNoTracking().ApplyFilter(filter);

    private static IOrderedQueryable<Expense> Sort(IQueryable<Expense> query) =>
        query.OrderByDescending(expense => expense.Date).ThenBy(expense => expense.Id);
}
