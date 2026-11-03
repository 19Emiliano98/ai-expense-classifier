using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Export;
using ExpenseClassifier.Application.Expenses.UpdateCategory;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseClassifier.IntegrationTests;

[TestFixture]
public sealed class UpdateAndExportTests : ApiTestBase
{
    [Test]
    public async Task UpdateCategory_PersistsTheManualCorrection()
    {
        var imported = await ImportSampleAsync();
        var expense = imported.Expenses.First(candidate => candidate.Category == "Shopping");

        using var response = await PutCategoryAsync(expense.Id, "Entertainment");
        var updated = await ReadAsync<ExpenseDto>(response);
        var reloaded = await FindAsync(expense.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(updated.Category, Is.EqualTo("Entertainment"));
            Assert.That(reloaded.Category, Is.EqualTo("Entertainment"));
            Assert.That(reloaded.ClassificationSource, Is.EqualTo(ClassificationSource.Manual));
        }
    }

    [Test]
    public async Task UpdateCategory_ForUnknownExpense_ReturnsNotFound()
    {
        using var response = await PutCategoryAsync(Guid.NewGuid(), "Food");

        var problem = await ReadAsync<ProblemDetails>(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(problem.Status, Is.EqualTo(StatusCodes.Status404NotFound));
        }
    }

    [Test]
    public async Task UpdateCategory_WithUnknownCategory_ReturnsValidationProblem()
    {
        var imported = await ImportSampleAsync();

        using var response = await PutCategoryAsync(imported.Expenses[0].Id, "Travel");

        var problem = await ReadAsync<HttpValidationProblemDetails>(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem.Errors["Category"].Single(), Does.StartWith("Unknown category 'Travel'"));
        }
    }

    [Test]
    public async Task Export_ReturnsAWorkbookWithDetailAndSummarySheets()
    {
        var imported = await ImportSampleAsync();

        using var response = await Client.GetAsync("/api/expenses/export");
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());

        var expenses = workbook.Worksheet("Expenses");
        var summary = workbook.Worksheet("Summary");
        var categoryCount = imported.Expenses.Select(expense => expense.Category).Distinct().Count();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo(ExportExpensesUseCase.ExcelContentType));
            Assert.That(response.Content.Headers.ContentDisposition?.FileName, Does.EndWith(".xlsx"));
            Assert.That(expenses.Cell(1, 1).GetString(), Is.EqualTo("Date"));
            Assert.That(expenses.LastRowUsed()?.RowNumber(), Is.EqualTo(1 + 30 + 1));
            Assert.That(summary.Cell(1, 1).GetString(), Is.EqualTo("Category"));
            Assert.That(summary.LastRowUsed()?.RowNumber(), Is.EqualTo(1 + categoryCount + 1));
        }
    }

    private Task<HttpResponseMessage> PutCategoryAsync(Guid expenseId, string category) =>
        Client.PutAsJsonAsync($"/api/expenses/{expenseId}/category", new UpdateExpenseCategoryRequest(category));

    private async Task<ExpenseDto> FindAsync(Guid expenseId)
    {
        using var response = await Client.GetAsync("/api/expenses?pageSize=100");
        var page = await ReadAsync<PagedResult<ExpenseDto>>(response);

        return page.Items.Single(expense => expense.Id == expenseId);
    }
}
