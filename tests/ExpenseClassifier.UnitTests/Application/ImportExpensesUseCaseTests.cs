using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Application.Expenses.Import;
using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.UnitTests.TestData;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseClassifier.UnitTests.Application;

[TestFixture]
public sealed class ImportExpensesUseCaseTests
{
    private IExpenseFileParser _parser = null!;
    private IExpenseClassifier _classifier = null!;
    private IExpenseRepository _expenseRepository = null!;
    private IUnitOfWork _unitOfWork = null!;
    private ImportExpensesUseCase _useCase = null!;

    [SetUp]
    public void SetUp()
    {
        _parser = Substitute.For<IExpenseFileParser>();
        _classifier = Substitute.For<IExpenseClassifier>();
        _expenseRepository = Substitute.For<IExpenseRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();

        var categoryRepository = Substitute.For<ICategoryRepository>();
        categoryRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(TestCategories.All);

        _useCase = new ImportExpensesUseCase(
            _parser,
            _classifier,
            categoryRepository,
            _expenseRepository,
            _unitOfWork,
            new FakeTimeProvider(TestExpenses.Now),
            Options.Create(new ImportOptions { MaxFileSizeBytes = 1024 }),
            NullLogger<ImportExpensesUseCase>.Instance);
    }

    [Test]
    public async Task ExecuteAsync_ClassifiesAndPersistsValidRows()
    {
        GivenParsedRows(Row(2, "Burger King"), Row(3, "Uber trip"));
        GivenClassifierReturns(
            ExpenseClassification.Classified(0, DefaultCategories.Food),
            ExpenseClassification.Classified(1, DefaultCategories.Transport));

        var result = await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ImportedCount, Is.EqualTo(2));
            Assert.That(result.ClassifiedByAiCount, Is.EqualTo(2));
            Assert.That(result.Expenses.Select(expense => expense.Category), Is.EqualTo(new[] { "Food", "Transport" }));
            Assert.That(result.Expenses.All(expense => expense.ClassificationSource == ClassificationSource.Ai), Is.True);
        }

        await _expenseRepository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<Expense>>(expenses => expenses.Count() == 2), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ExecuteAsync_ReportsParserAndDomainErrorsWithoutStoppingTheImport()
    {
        var parserError = new ImportRowError(3, ["Amount 'abc' is not a valid number."]);
        var futureRow = Row(4, "Concert tickets", date: DateOnly.FromDateTime(TestExpenses.Now.UtcDateTime).AddDays(5));
        GivenParseResult(new ExpenseFileParseResult([Row(2, "Pharmacy"), futureRow], [parserError]));
        GivenClassifierReturns(ExpenseClassification.Classified(0, DefaultCategories.Health));

        var result = await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.TotalRows, Is.EqualTo(3));
            Assert.That(result.ImportedCount, Is.EqualTo(1));
            Assert.That(result.FailedCount, Is.EqualTo(2));
            Assert.That(result.FailedRows.Select(error => error.RowNumber), Is.EqualTo(new[] { 3, 4 }));
            Assert.That(result.FailedRows[1].Errors.Single(), Does.Contain("future"));
        }
    }

    [Test]
    public async Task ExecuteAsync_WhenClassifierFallsBack_KeepsExpenseUncategorized()
    {
        GivenParsedRows(Row(2, "Unknown merchant"));
        GivenClassifierReturns(ExpenseClassification.Fallback(0, DefaultCategories.Uncategorized));

        var result = await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        var expense = result.Expenses.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(expense.Category, Is.EqualTo(DefaultCategories.Uncategorized));
            Assert.That(expense.ClassificationSource, Is.EqualTo(ClassificationSource.Fallback));
            Assert.That(result.UncategorizedCount, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task ExecuteAsync_WhenClassifierReturnsUnknownCategory_KeepsExpenseUncategorized()
    {
        GivenParsedRows(Row(2, "Gym membership"));
        GivenClassifierReturns(ExpenseClassification.Classified(0, "Fitness"));

        var result = await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        Assert.That(result.Expenses.Single().Category, Is.EqualTo(DefaultCategories.Uncategorized));
    }

    [Test]
    public async Task ExecuteAsync_SendsOnlyAssignableCategoriesToTheClassifier()
    {
        GivenParsedRows(Row(2, "Netflix"));
        GivenClassifierReturns(ExpenseClassification.Classified(0, DefaultCategories.Entertainment));

        await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        await _classifier.Received(1).ClassifyAsync(
            Arg.Any<IReadOnlyList<ExpenseToClassify>>(),
            Arg.Is<IReadOnlyCollection<string>>(categories =>
                categories.Count == 7 && !categories.Contains(DefaultCategories.Uncategorized)),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ExecuteAsync_WithoutValidRows_SkipsClassificationAndPersistence()
    {
        GivenParseResult(new ExpenseFileParseResult([], [new ImportRowError(2, ["Description is required."])]));

        var result = await _useCase.ExecuteAsync(Command(), CancellationToken.None);

        Assert.That(result.ImportedCount, Is.Zero);
        await _classifier.DidNotReceiveWithAnyArgs().ClassifyAsync(default!, default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [TestCase("expenses.txt", 10)]
    [TestCase("expenses.csv", 0)]
    [TestCase("expenses.csv", 2048)]
    public async Task ExecuteAsync_WithInvalidFile_ThrowsValidationException(string fileName, long length)
    {
        var command = new ImportExpensesCommand(Stream.Null, fileName, length);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => _useCase.ExecuteAsync(command, CancellationToken.None));

        Assert.That(exception?.Errors, Does.ContainKey("file"));
    }

    private static ImportExpensesCommand Command() => new(Stream.Null, "expenses.csv", 100);

    private static ParsedExpense Row(int rowNumber, string description, decimal amount = 10m, DateOnly? date = null) =>
        new(rowNumber, date ?? TestExpenses.Yesterday, description, amount);

    private void GivenParsedRows(params ParsedExpense[] rows) => GivenParseResult(new ExpenseFileParseResult(rows, []));

    private void GivenParseResult(ExpenseFileParseResult result) =>
        _parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns(result);

    private void GivenClassifierReturns(params ExpenseClassification[] classifications) =>
        _classifier
            .ClassifyAsync(Arg.Any<IReadOnlyList<ExpenseToClassify>>(), Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(classifications);
}
