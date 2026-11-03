using ExpenseClassifier.Domain.Categories;

namespace ExpenseClassifier.Application.Abstractions.Persistence;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken);
}
