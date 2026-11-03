using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal sealed class ClosedXmlExcelExporter : IExcelExporter
{
    public IExcelWorkbookBuilder CreateWorkbook() => new ClosedXmlWorkbookBuilder();

    public byte[] Export<T>(IEnumerable<T> rows, string? sheetName = null) =>
        CreateWorkbook().AddSheet(rows, sheetName).Build();
}
