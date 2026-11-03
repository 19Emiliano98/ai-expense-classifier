using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Summary;

namespace ExpenseClassifier.UnitTests.Application;

[TestFixture]
public sealed class GetExpenseSummaryUseCaseTests
{
    private IExpenseRepository _repository = null!;
    private GetExpenseSummaryUseCase _useCase = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IExpenseRepository>();
        _useCase = new GetExpenseSummaryUseCase(_repository);
    }

    [Test]
    public async Task ExecuteAsync_CalculatesTotalsAndSharesOrderedByAmount()
    {
        GivenTotals(
            new CategoryTotal("Transport", 2, 25m),
            new CategoryTotal("Food", 3, 75m));

        var summary = await _useCase.ExecuteAsync(ExpenseFilter.None, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.TotalAmount, Is.EqualTo(100m));
            Assert.That(summary.ExpenseCount, Is.EqualTo(5));
            Assert.That(summary.Categories.Select(category => category.Category), Is.EqualTo(new[] { "Food", "Transport" }));
            Assert.That(summary.Categories.Select(category => category.Share), Is.EqualTo(new[] { 0.75m, 0.25m }));
        }
    }

    [Test]
    public async Task ExecuteAsync_WithoutExpenses_ReturnsAnEmptySummary()
    {
        GivenTotals();

        var summary = await _useCase.ExecuteAsync(ExpenseFilter.None, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.TotalAmount, Is.Zero);
            Assert.That(summary.Categories, Is.Empty);
        }
    }

    private void GivenTotals(params CategoryTotal[] totals) =>
        _repository.GetTotalsByCategoryAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>()).Returns(totals);
}
