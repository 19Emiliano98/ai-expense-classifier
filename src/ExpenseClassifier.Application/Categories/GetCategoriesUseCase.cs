using ExpenseClassifier.Application.Abstractions.Persistence;

namespace ExpenseClassifier.Application.Categories;

public sealed class GetCategoriesUseCase(ICategoryRepository categoryRepository)
{
    public async Task<IReadOnlyList<CategoryDto>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.GetAllAsync(cancellationToken);

        return [.. categories.Select(category => new CategoryDto(category.Id, category.Name))];
    }
}

public sealed record CategoryDto(int Id, string Name);
