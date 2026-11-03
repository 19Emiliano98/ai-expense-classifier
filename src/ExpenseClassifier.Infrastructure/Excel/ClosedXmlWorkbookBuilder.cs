using ClosedXML.Excel;
using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal sealed class ClosedXmlWorkbookBuilder : IExcelWorkbookBuilder
{
    private readonly List<Action<XLWorkbook>> _sheetWriters = [];

    public IExcelWorkbookBuilder AddSheet<T>(IEnumerable<T> rows, string? sheetName = null)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var layout = ExcelSheetLayout<T>.Instance;
        _sheetWriters.Add(workbook => ExcelSheetWriter.Write(workbook, layout, rows, sheetName));

        return this;
    }

    public byte[] Build()
    {
        if (_sheetWriters.Count == 0)
        {
            throw new InvalidOperationException("At least one sheet must be added before building the workbook.");
        }

        using var workbook = new XLWorkbook();
        _sheetWriters.ForEach(writeSheet => writeSheet(workbook));

        return Save(workbook);
    }

    private static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
