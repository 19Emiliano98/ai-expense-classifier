using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Application.Expenses.UpdateCategory;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.UnitTests.TestData;

namespace ExpenseClassifier.UnitTests.Application;

[TestFixture]
public sealed class UpdateExpenseCategoryUseCaseTests
{
    private IExpenseRepository _expenseRepository = null!;
    private IUnitOfWork _unitOfWork = null!;
    private UpdateExpenseCategoryUseCase _useCase = null!;

    [SetUp]
    public void SetUp()
    {
        _expenseRepository = Substitute.For<IExpenseRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();

        var categoryRepository = Substitute.For<ICategoryRepository>();
        categoryRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(TestCategories.All);

        _useCase = new UpdateExpenseCategoryUseCase(_expenseRepository, categoryRepository, _unitOfWork);
    }

    [Test]
    public async Task ExecuteAsync_ChangesTheCategoryAndMarksItAsManual()
    {
        var expense = GivenExistingExpense();

        var result = await _useCase.ExecuteAsync(expense.Id, new UpdateExpenseCategoryRequest("health"), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Category, Is.EqualTo("Health"));
            Assert.That(result.ClassificationSource, Is.EqualTo(ClassificationSource.Manual));
        }

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ExecuteAsync_WhenExpenseDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _useCase.ExecuteAsync(Guid.NewGuid(), new UpdateExpenseCategoryRequest("Food"), CancellationToken.None));
    }

    [Test]
    public async Task ExecuteAsync_WithUnknownCategory_ThrowsValidationListingValidCategories()
    {
        var expense = GivenExistingExpense();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _useCase.ExecuteAsync(expense.Id, new UpdateExpenseCategoryRequest("Travel"), CancellationToken.None));

        Assert.That(exception?.Errors["Category"].Single(), Does.Contain("Valid categories: Food"));
    }

    [Test]
    public async Task ExecuteAsync_WithBlankCategory_ThrowsValidationWithoutTouchingStorage()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _useCase.ExecuteAsync(Guid.NewGuid(), new UpdateExpenseCategoryRequest(" "), CancellationToken.None));

        await _expenseRepository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    private Expense GivenExistingExpense()
    {
        var expense = TestExpenses.Create(description: "Pharmacy", category: TestCategories.Food);
        _expenseRepository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);
        return expense;
    }
}
