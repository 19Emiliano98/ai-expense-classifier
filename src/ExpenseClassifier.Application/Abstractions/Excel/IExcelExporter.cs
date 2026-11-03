namespace ExpenseClassifier.Application.Abstractions.Excel;

public interface IExcelExporter
{
    IExcelWorkbookBuilder CreateWorkbook();

    byte[] Export<T>(IEnumerable<T> rows, string? sheetName = null);
}
