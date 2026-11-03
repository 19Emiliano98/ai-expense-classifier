using ExpenseClassifier.Application.Abstractions.Excel;
using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Export;
using ExpenseClassifier.UnitTests.TestData;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseClassifier.UnitTests.Application;

[TestFixture]
public sealed class ExportExpensesUseCaseTests
{
    private static readonly byte[] WorkbookContent = [1, 2, 3];

    private IExpenseRepository _repository = null!;
    private IExcelWorkbookBuilder _workbook = null!;
    private ExportExpensesUseCase _useCase = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IExpenseRepository>();
        _workbook = Substitute.For<IExcelWorkbookBuilder>();
        _workbook.AddSheet(Arg.Any<IEnumerable<ExpenseExportRow>>(), Arg.Any<string?>()).Returns(_workbook);
        _workbook.AddSheet(Arg.Any<IEnumerable<CategorySummaryExportRow>>(), Arg.Any<string?>()).Returns(_workbook);
        _workbook.Build().Returns(WorkbookContent);

        var exporter = Substitute.For<IExcelExporter>();
        exporter.CreateWorkbook().Returns(_workbook);

        _useCase = new ExportExpensesUseCase(_repository, exporter, new FakeTimeProvider(TestExpenses.Now));
    }

    [Test]
    public async Task ExecuteAsync_BuildsAWorkbookWithDetailAndSummarySheets()
    {
        var expense = TestExpenses.Create(amount: 30m, category: TestCategories.Food);
        _repository.ListAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>()).Returns([expense]);
        _repository
            .GetTotalsByCategoryAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>())
            .Returns([new CategoryTotal("Food", 1, 30m)]);

        var file = await _useCase.ExecuteAsync(ExpenseFilter.None, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(file.Content, Is.EqualTo(WorkbookContent));
            Assert.That(file.FileName, Is.EqualTo("expenses-20261010-120000.xlsx"));
            Assert.That(file.ContentType, Is.EqualTo(ExportExpensesUseCase.ExcelContentType));
        }

        _workbook.Received(1).AddSheet(
            Arg.Is<IEnumerable<ExpenseExportRow>>(rows => rows.Single().Id == expense.Id && rows.Single().Category == "Food"),
            Arg.Any<string?>());
        _workbook.Received(1).AddSheet(
            Arg.Is<IEnumerable<CategorySummaryExportRow>>(rows => rows.Single().Share == 1m),
            Arg.Any<string?>());
    }
}
