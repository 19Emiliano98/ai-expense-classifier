using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace ExpenseClassifier.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(ExpenseDbContext dbContext) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Categories
            .OrderBy(category => category.Id)
            .ToListAsync(cancellationToken);
}
