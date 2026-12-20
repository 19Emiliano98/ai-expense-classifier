using System.Net;
using ExpenseClassifier.Web.Api;
using ExpenseClassifier.Web.Api.Models;
using ExpenseClassifier.Web.Components.Pages;
using ExpenseClassifier.Web.Tests.TestData;
using Microsoft.AspNetCore.Components.Forms;

namespace ExpenseClassifier.Web.Tests.Pages;

[TestFixture]
public sealed class ImportTests : ComponentTestBase
{
    private const string Csv = "Date,Description,Amount\n2026-09-01,Weekly groceries,54.20";

    [Test]
    public void ImportButton_IsDisabledUntilAFileIsSelected()
    {
        var page = Context.Render<Import>();

        Assert.That(page.Find(".btn-primary").HasAttribute("disabled"), Is.True);
    }

    [Test]
    public void Import_SendsTheFileAndShowsTheAiClassificationAndTheRejectedRows()
    {
        string? uploadedContent = null;
        string? uploadedName = null;
        Api.ImportAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            uploadedContent = new StreamReader(call.Arg<Stream>()).ReadToEnd();
            uploadedName = call.Arg<string>();
            return Result();
        });

        var page = Context.Render<Import>();
        SelectFileAndImport(page);

        page.WaitForAssertion(() =>
        {
            var tables = page.FindAll("table");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(uploadedContent, Is.EqualTo(Csv));
                Assert.That(uploadedName, Is.EqualTo("expenses.csv"));
                Assert.That(tables, Has.Count.EqualTo(2));
                Assert.That(tables[0].TextContent, Does.Contain("Amount 'abc' is not a valid number."));
                Assert.That(tables[1].TextContent, Does.Contain("Weekly groceries").And.Contain("Food").And.Contain("AI"));
            }
        });
    }

    [Test]
    public void Import_WhenTheApiRejectsTheFile_ShowsTheReason()
    {
        Api.ImportAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ImportResult>(new ApiException(
                HttpStatusCode.BadRequest,
                "Missing required columns: Amount.",
                [])));

        var page = Context.Render<Import>();
        SelectFileAndImport(page);

        page.WaitForAssertion(() =>
            Assert.That(page.Find(".alert-error").TextContent, Does.Contain("Missing required columns: Amount.")));
    }

    private static ImportResult Result() => new(
        TotalRows: 2,
        ImportedCount: 1,
        FailedCount: 1,
        ClassifiedByAiCount: 1,
        UncategorizedCount: 0,
        FailedRows: [new ImportRowError(3, ["Amount 'abc' is not a valid number."])],
        Expenses: [WebTestData.Expense()]);

    private static void SelectFileAndImport(IRenderedComponent<Import> page)
    {
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(Csv, "expenses.csv"));
        page.Find(".btn-primary").Click();
    }
}
