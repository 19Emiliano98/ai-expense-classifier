using ClosedXML.Excel;
using ExpenseClassifier.Infrastructure.Excel;

namespace ExpenseClassifier.UnitTests.Infrastructure.Excel;

[TestFixture]
public sealed class ClosedXmlExcelExporterTests
{
    private static readonly DecoratedRow[] DecoratedRows =
    [
        new() { Date = new DateOnly(2026, 9, 1), Amount = 10.5m, Method = PaymentMethod.Cash, InternalCode = "X1", Notes = "Lunch" },
        new() { Date = new DateOnly(2026, 9, 2), Amount = 20m, Method = PaymentMethod.CreditCard },
    ];

    private readonly ClosedXmlExcelExporter _exporter = new();

    [Test]
    public void Export_UsesAttributesForHeadersOrderAndSheetName()
    {
        using var workbook = Open(_exporter.Export(DecoratedRows));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Name, Is.EqualTo("Purchases"));
            Assert.That(ReadHeaders(sheet), Is.EqualTo(new[] { "Purchase Date", "Amount ($)", "Paid With", "Notes" }));
        }
    }

    [Test]
    public void Export_WritesTypedCellValuesAndIgnoresExcludedProperties()
    {
        using var workbook = Open(_exporter.Export(DecoratedRows));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Cell(2, 1).GetDateTime(), Is.EqualTo(new DateTime(2026, 9, 1)));
            Assert.That(sheet.Cell(2, 2).GetDouble(), Is.EqualTo(10.5));
            Assert.That(sheet.Cell(2, 3).GetString(), Is.EqualTo("Cash"));
            Assert.That(sheet.Cell(3, 4).IsEmpty(), Is.True);
            Assert.That(sheet.CellsUsed().Select(cell => cell.GetString()), Has.None.EqualTo("X1"));
        }
    }

    [Test]
    public void Export_AppliesConfiguredAndDefaultFormatsAndWidths()
    {
        using var workbook = Open(_exporter.Export(DecoratedRows));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Cell(2, 1).Style.NumberFormat.Format, Is.EqualTo(ExcelDefaultFormats.Date));
            Assert.That(sheet.Cell(2, 2).Style.NumberFormat.Format, Is.EqualTo("0.000"));
            Assert.That(sheet.Column(1).Width, Is.EqualTo(14));
            Assert.That(sheet.Column(2).Width, Is.EqualTo(15));
        }
    }

    [Test]
    public void Export_AddsATotalsRowForAggregatedColumns()
    {
        using var workbook = Open(_exporter.Export(DecoratedRows));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Cell(4, 1).GetString(), Is.EqualTo(ExcelSheetWriter.TotalsLabel));
            Assert.That(sheet.Cell(4, 2).FormulaA1, Is.EqualTo("SUM(B2:B3)"));
            Assert.That(sheet.Cell(4, 2).Style.Font.Bold, Is.True);
        }
    }

    [Test]
    public void Export_WithoutAttributes_FallsBackToConventions()
    {
        var rows = new[] { new PlainRow("Keyboard", 3, 49.99, new DateTime(2026, 9, 10, 14, 30, 0)) };

        using var workbook = Open(_exporter.Export(rows));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.Name, Is.EqualTo(nameof(PlainRow)));
            Assert.That(ReadHeaders(sheet), Is.EqualTo(new[] { "Product Name", "Units Sold", "Unit Price", "Sold At" }));
            Assert.That(sheet.Cell(2, 3).Style.NumberFormat.Format, Is.EqualTo(ExcelDefaultFormats.Decimal));
            Assert.That(sheet.Cell(2, 4).Style.NumberFormat.Format, Is.EqualTo(ExcelDefaultFormats.DateTime));
        }
    }

    [Test]
    public void Export_SupportsAnonymousTypes()
    {
        var rows = new[] { new { City = "Madrid", Visitors = 1200 } };

        using var workbook = Open(_exporter.Export(rows, "Visits"));
        var sheet = workbook.Worksheet("Visits");

        Assert.That(sheet.Cell(2, 2).GetDouble(), Is.EqualTo(1200));
    }

    [Test]
    public void Export_WithEmptyCollection_WritesOnlyTheHeader()
    {
        using var workbook = Open(_exporter.Export(Array.Empty<DecoratedRow>()));
        var sheet = workbook.Worksheet(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sheet.LastRowUsed()?.RowNumber(), Is.EqualTo(1));
            Assert.That(ReadHeaders(sheet), Has.Count.EqualTo(4));
        }
    }

    [Test]
    public void CreateWorkbook_WithSeveralSheets_KeepsSheetNamesUniqueAndValid()
    {
        var content = _exporter.CreateWorkbook()
            .AddSheet(DecoratedRows)
            .AddSheet(DecoratedRows)
            .AddSheet(DecoratedRows, "Q3: [draft] report/2026 with a very long name")
            .Build();

        using var workbook = Open(content);
        var names = workbook.Worksheets.Select(sheet => sheet.Name).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(names[0], Is.EqualTo("Purchases"));
            Assert.That(names[1], Is.EqualTo("Purchases (2)"));
            Assert.That(names[2], Is.EqualTo("Q3 draft report2026 with a very"));
            Assert.That(names[2], Has.Length.LessThanOrEqualTo(ExcelSheetName.MaxLength));
        }
    }

    [Test]
    public void Build_WithoutSheets_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _exporter.CreateWorkbook().Build());
    }

    [Test]
    public void AddSheet_ForTypeWithoutProperties_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _exporter.CreateWorkbook().AddSheet(new[] { new RowWithoutProperties() }));

        Assert.That(exception?.Message, Does.Contain(nameof(RowWithoutProperties)));
    }

    private static XLWorkbook Open(byte[] content) => new(new MemoryStream(content));

    private static List<string> ReadHeaders(IXLWorksheet sheet) =>
        [.. sheet.Row(1).CellsUsed().Select(cell => cell.GetString())];
}
