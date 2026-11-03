using System.Text;
using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Infrastructure.Import;

namespace ExpenseClassifier.UnitTests.Infrastructure.Import;

[TestFixture]
public sealed class CsvExpenseFileParserTests
{
    private readonly CsvExpenseFileParser _parser = new();

    [Test]
    public async Task ParseAsync_WithValidRows_ReturnsParsedExpensesWithRowNumbers()
    {
        var result = await ParseAsync(
            """
            Date,Description,Amount
            2026-09-01,Supermarket groceries,85.40
            2026-09-02,"Dinner, drinks and dessert",42
            15/09/2026,Monthly gym membership,"1,250.00"
            """);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.Expenses, Has.Count.EqualTo(3));
            Assert.That(result.Expenses[0], Is.EqualTo(new ParsedExpense(2, new DateOnly(2026, 9, 1), "Supermarket groceries", 85.40m)));
            Assert.That(result.Expenses[1].Description, Is.EqualTo("Dinner, drinks and dessert"));
            Assert.That(result.Expenses[2].Date, Is.EqualTo(new DateOnly(2026, 9, 15)));
            Assert.That(result.Expenses[2].Amount, Is.EqualTo(1250m));
        }
    }

    [Test]
    public async Task ParseAsync_WithSemicolonsReorderedAndLowercaseHeaders_ParsesRows()
    {
        var result = await ParseAsync(
            """
            amount;description;date
            12.50;Uber trip;2026-09-03
            """);

        Assert.That(result.Expenses.Single(), Is.EqualTo(new ParsedExpense(2, new DateOnly(2026, 9, 3), "Uber trip", 12.50m)));
    }

    [Test]
    public async Task ParseAsync_WithInvalidRows_ReportsEveryProblemAndKeepsValidRows()
    {
        var result = await ParseAsync(
            """
            Date,Description,Amount
            2026-09-01,Coffee,3.20
            not-a-date,,abc
            2026-09-05,Pharmacy,
            """);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Expenses.Select(expense => expense.RowNumber), Is.EqualTo(new[] { 2 }));
            Assert.That(result.Errors.Select(error => error.RowNumber), Is.EqualTo(new[] { 3, 4 }));
            Assert.That(result.Errors[0].Errors, Has.Count.EqualTo(3));
            Assert.That(result.Errors[0].Errors, Has.Some.Contains("'not-a-date' is not a valid date"));
            Assert.That(result.Errors[0].Errors, Has.Some.Contains("Description is required"));
            Assert.That(result.Errors[0].Errors, Has.Some.Contains("'abc' is not a valid number"));
            Assert.That(result.Errors[1].Errors.Single(), Is.EqualTo("Amount is required."));
            Assert.That(result.TotalRows, Is.EqualTo(3));
        }
    }

    [Test]
    public async Task ParseAsync_WithMissingColumns_ThrowsInvalidImportFile()
    {
        var exception = await Assert.ThrowsAsync<InvalidImportFileException>(() => ParseAsync(
            """
            Date,Concept
            2026-09-01,Coffee
            """));

        Assert.That(exception?.Message, Does.Contain("Missing required columns: Description, Amount"));
    }

    [Test]
    public async Task ParseAsync_WithEmptyFile_ThrowsInvalidImportFile()
    {
        var exception = await Assert.ThrowsAsync<InvalidImportFileException>(() => ParseAsync(string.Empty));

        Assert.That(exception?.Message, Is.EqualTo("The file is empty."));
    }

    [Test]
    public async Task ParseAsync_WithHeaderOnly_ThrowsInvalidImportFile()
    {
        var exception = await Assert.ThrowsAsync<InvalidImportFileException>(() => ParseAsync("Date,Description,Amount"));

        Assert.That(exception?.Message, Does.Contain("does not contain any expense rows"));
    }

    private Task<ExpenseFileParseResult> ParseAsync(string content)
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return _parser.ParseAsync(stream, CancellationToken.None);
    }
}
