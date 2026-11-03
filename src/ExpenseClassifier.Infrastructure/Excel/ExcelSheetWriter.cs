using ClosedXML.Excel;
using ExpenseClassifier.Application.Abstractions.Excel;

namespace ExpenseClassifier.Infrastructure.Excel;

internal static class ExcelSheetWriter
{
    public const string TotalsLabel = "Total";

    private const int HeaderRow = 1;
    private const int FirstDataRow = 2;
    private const double MaxAutoFitWidth = 60;
    private static readonly XLColor HeaderBackground = XLColor.FromHtml("#DDEBF7");

    public static void Write<T>(XLWorkbook workbook, ExcelSheetLayout<T> layout, IEnumerable<T> rows, string? sheetName)
    {
        var worksheet = workbook.Worksheets.Add(ExcelSheetName.CreateUnique(workbook.Worksheets, sheetName ?? layout.DefaultSheetName));

        WriteHeader(worksheet, layout.Columns);
        var lastDataRow = WriteRows(worksheet, layout.Columns, rows);
        var lastRow = WriteTotalsRow(worksheet, layout, lastDataRow);

        ApplyColumnFormats(worksheet, layout.Columns, lastRow);
        ApplyColumnWidths(worksheet, layout.Columns);
        ApplyTableFeatures(worksheet, layout.Columns.Count, lastDataRow);
    }

    private static void WriteHeader<T>(IXLWorksheet worksheet, IReadOnlyList<ExcelColumn<T>> columns)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            worksheet.Cell(HeaderRow, index + 1).Value = columns[index].Header;
        }

        var header = worksheet.Range(HeaderRow, 1, HeaderRow, columns.Count);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = HeaderBackground;
        header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
    }

    private static int WriteRows<T>(IXLWorksheet worksheet, IReadOnlyList<ExcelColumn<T>> columns, IEnumerable<T> rows)
    {
        var rowNumber = HeaderRow;

        foreach (var row in rows)
        {
            rowNumber++;
            WriteRow(worksheet, columns, row, rowNumber);
        }

        return rowNumber;
    }

    private static void WriteRow<T>(IXLWorksheet worksheet, IReadOnlyList<ExcelColumn<T>> columns, T row, int rowNumber)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            worksheet.Cell(rowNumber, index + 1).Value = ExcelCellValueConverter.Convert(columns[index].GetValue(row));
        }
    }

    private static int WriteTotalsRow<T>(IXLWorksheet worksheet, ExcelSheetLayout<T> layout, int lastDataRow)
    {
        if (!layout.HasAggregates || lastDataRow < FirstDataRow)
        {
            return lastDataRow;
        }

        var totalsRow = lastDataRow + 1;

        for (var index = 0; index < layout.Columns.Count; index++)
        {
            WriteTotalsCell(worksheet.Cell(totalsRow, index + 1), layout.Columns[index], index, lastDataRow);
        }

        var totals = worksheet.Range(totalsRow, 1, totalsRow, layout.Columns.Count);
        totals.Style.Font.Bold = true;
        totals.Style.Border.TopBorder = XLBorderStyleValues.Thin;

        return totalsRow;
    }

    private static void WriteTotalsCell<T>(IXLCell cell, ExcelColumn<T> column, int columnIndex, int lastDataRow)
    {
        if (column.HasAggregate)
        {
            var columnLetter = cell.WorksheetColumn().ColumnLetter();
            cell.FormulaA1 = $"{ToExcelFunction(column.Aggregate)}({columnLetter}{FirstDataRow}:{columnLetter}{lastDataRow})";
        }
        else if (columnIndex == 0)
        {
            cell.Value = TotalsLabel;
        }
    }

    private static string ToExcelFunction(ExcelAggregate aggregate) => aggregate switch
    {
        ExcelAggregate.Sum => "SUM",
        ExcelAggregate.Average => "AVERAGE",
        ExcelAggregate.Count => "COUNT",
        ExcelAggregate.Min => "MIN",
        ExcelAggregate.Max => "MAX",
        _ => throw new ArgumentOutOfRangeException(nameof(aggregate), aggregate, "Unsupported aggregate."),
    };

    private static void ApplyColumnFormats<T>(IXLWorksheet worksheet, IReadOnlyList<ExcelColumn<T>> columns, int lastRow)
    {
        if (lastRow < FirstDataRow)
        {
            return;
        }

        for (var index = 0; index < columns.Count; index++)
        {
            if (columns[index].Format is { } format)
            {
                worksheet.Range(FirstDataRow, index + 1, lastRow, index + 1).Style.NumberFormat.Format = format;
            }
        }
    }

    private static void ApplyColumnWidths<T>(IXLWorksheet worksheet, IReadOnlyList<ExcelColumn<T>> columns)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            var worksheetColumn = worksheet.Column(index + 1);

            if (columns[index].HasFixedWidth)
            {
                worksheetColumn.Width = columns[index].Width;
            }
            else
            {
                worksheetColumn.AdjustToContents();
                worksheetColumn.Width = Math.Min(worksheetColumn.Width, MaxAutoFitWidth);
            }
        }
    }

    private static void ApplyTableFeatures(IXLWorksheet worksheet, int columnCount, int lastDataRow)
    {
        worksheet.SheetView.FreezeRows(HeaderRow);
        worksheet.Range(HeaderRow, 1, lastDataRow, columnCount).SetAutoFilter();
    }
}
