using ExpenseClassifier.Application.Abstractions.Excel;
using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Application.Common.Validation;
using ExpenseClassifier.Application.Expenses.Summary;

namespace ExpenseClassifier.Application.Expenses.Export;

public sealed class ExportExpensesUseCase(
    IExpenseRepository expenseRepository,
    IExcelExporter excelExporter,
    TimeProvider timeProvider)
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public async Task<ExportedFile> ExecuteAsync(ExpenseFilter filter, CancellationToken cancellationToken)
    {
        filter.Validate(new ValidationErrorCollector()).ThrowIfAny();

        var expenses = await expenseRepository.ListAsync(filter, cancellationToken);
        var totals = await expenseRepository.GetTotalsByCategoryAsync(filter, cancellationToken);
        var summary = ExpenseSummaryCalculator.Calculate(totals);

        var content = excelExporter.CreateWorkbook()
            .AddSheet(expenses.Select(ExpenseExportRow.From))
            .AddSheet(summary.Categories.Select(CategorySummaryExportRow.From))
            .Build();

        return new ExportedFile(content, BuildFileName(), ExcelContentType);
    }

    private string BuildFileName() => $"expenses-{timeProvider.GetUtcNow():yyyyMMdd-HHmmss}.xlsx";
}
