using ExpenseClassifier.Infrastructure.Excel;

namespace ExpenseClassifier.UnitTests.Infrastructure.Excel;

[TestFixture]
public sealed class ExcelSheetNameTests
{
    [TestCase("Summary", "Summary")]
    [TestCase("2026/09: [Q3]", "202609 Q3")]
    [TestCase("'quoted'", "quoted")]
    [TestCase("***", "Sheet")]
    [TestCase("   ", "Sheet")]
    public void Sanitize_RemovesCharactersExcelDoesNotAllow(string requested, string expected)
    {
        Assert.That(ExcelSheetName.Sanitize(requested), Is.EqualTo(expected));
    }

    [Test]
    public void Sanitize_TruncatesToTheExcelLimit()
    {
        Assert.That(ExcelSheetName.Sanitize(new string('a', 40)), Has.Length.EqualTo(ExcelSheetName.MaxLength));
    }

    [TestCase("TotalAmount", "Total Amount")]
    [TestCase("VATNumber", "VAT Number")]
    [TestCase("Amount2026Total", "Amount2026 Total")]
    [TestCase("Id", "Id")]
    public void HeaderText_SplitsPascalCaseIntoWords(string propertyName, string expected)
    {
        Assert.That(ExcelHeaderText.FromPropertyName(propertyName), Is.EqualTo(expected));
    }
}
