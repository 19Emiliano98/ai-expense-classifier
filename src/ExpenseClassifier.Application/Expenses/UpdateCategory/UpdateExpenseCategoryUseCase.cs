using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Application.Common.Validation;
using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Application.Expenses.UpdateCategory;

public sealed class UpdateExpenseCategoryUseCase(
    IExpenseRepository expenseRepository,
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<ExpenseDto> ExecuteAsync(Guid expenseId, UpdateExpenseCategoryRequest request, CancellationToken cancellationToken)
    {
        ValidateRequest(request);

        var expense = await FindExpenseAsync(expenseId, cancellationToken);
        var category = await FindCategoryAsync(request.Category, cancellationToken);

        expense.ChangeCategory(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ExpenseDto.From(expense);
    }

    private static void ValidateRequest(UpdateExpenseCategoryRequest request) =>
        new ValidationErrorCollector()
            .AddIf(string.IsNullOrWhiteSpace(request.Category), nameof(request.Category), "'Category' is required.")
            .ThrowIfAny();

    private async Task<Expense> FindExpenseAsync(Guid expenseId, CancellationToken cancellationToken) =>
        await expenseRepository.GetByIdAsync(expenseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Expense), expenseId);

    private async Task<Category> FindCategoryAsync(string categoryName, CancellationToken cancellationToken)
    {
        var catalog = new CategoryCatalog(await categoryRepository.GetAllAsync(cancellationToken));

        return catalog.Find(categoryName)
            ?? throw new RequestValidationException(
                nameof(UpdateExpenseCategoryRequest.Category),
                $"Unknown category '{categoryName}'. Valid categories: {string.Join(", ", catalog.Names)}.");
    }
}
