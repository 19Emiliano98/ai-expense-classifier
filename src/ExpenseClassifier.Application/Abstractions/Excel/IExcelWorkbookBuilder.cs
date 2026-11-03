namespace ExpenseClassifier.Application.Abstractions.Excel;

public interface IExcelWorkbookBuilder
{
    IExcelWorkbookBuilder AddSheet<T>(IEnumerable<T> rows, string? sheetName = null);

    byte[] Build();
}
