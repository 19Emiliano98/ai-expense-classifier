using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Queries;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.UnitTests.TestData;

namespace ExpenseClassifier.UnitTests.Application;

[TestFixture]
public sealed class GetExpensesUseCaseTests
{
    private IExpenseRepository _repository = null!;
    private GetExpensesUseCase _useCase = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IExpenseRepository>();
        _useCase = new GetExpensesUseCase(_repository);
    }

    [Test]
    public async Task ExecuteAsync_ReturnsTheRequestedPageMappedToDtos()
    {
        var expense = TestExpenses.Create(category: TestCategories.Food);
        var query = new GetExpensesQuery(Page: 2, PageSize: 1, Category: "Food");
        _repository
            .GetPageAsync(query.ToFilter(), 2, 1, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Expense>([expense], 2, 1, TotalCount: 3));

        var result = await _useCase.ExecuteAsync(query, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items.Single().Id, Is.EqualTo(expense.Id));
            Assert.That(result.Items.Single().Category, Is.EqualTo("Food"));
            Assert.That(result.TotalPages, Is.EqualTo(3));
            Assert.That(result.HasNextPage, Is.True);
        }
    }

    [TestCase(0, 20, "Page")]
    [TestCase(1, 0, "PageSize")]
    [TestCase(1, GetExpensesQuery.MaxPageSize + 1, "PageSize")]
    public async Task ExecuteAsync_WithInvalidPagination_ThrowsValidationException(int page, int pageSize, string expectedKey)
    {
        var query = new GetExpensesQuery(page, pageSize);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => _useCase.ExecuteAsync(query, CancellationToken.None));

        Assert.That(exception?.Errors, Does.ContainKey(expectedKey));
    }

    [Test]
    public async Task ExecuteAsync_WithInvertedDateRange_ThrowsValidationException()
    {
        var query = new GetExpensesQuery(From: new DateOnly(2026, 9, 30), To: new DateOnly(2026, 9, 1));

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => _useCase.ExecuteAsync(query, CancellationToken.None));

        Assert.That(exception?.Errors, Does.ContainKey(nameof(ExpenseFilter.From)));
    }
}
