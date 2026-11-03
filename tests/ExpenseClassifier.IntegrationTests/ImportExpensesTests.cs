using System.Net;
using System.Text;
using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseClassifier.IntegrationTests;

[TestFixture]
public sealed class ImportExpensesTests : ApiTestBase
{
    [Test]
    public async Task Import_SampleFile_ClassifiesEveryExpenseInBatches()
    {
        var result = await ImportSampleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.TotalRows, Is.EqualTo(30));
            Assert.That(result.ImportedCount, Is.EqualTo(30));
            Assert.That(result.FailedRows, Is.Empty);
            Assert.That(result.ClassifiedByAiCount, Is.EqualTo(30));
            Assert.That(Factory.ChatClient.RequestCount, Is.EqualTo(3));
            Assert.That(
                result.Expenses.All(expense => expense.Category == KeywordChatClient.CategoryFor(expense.Description)),
                Is.True);
        }
    }

    [Test]
    public async Task Import_FileWithInvalidRows_ImportsValidRowsAndReportsTheRest()
    {
        var result = await ImportSampleAsync(SampleFileWithErrors);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ImportedCount, Is.EqualTo(2));
            Assert.That(result.FailedCount, Is.EqualTo(5));
            Assert.That(result.FailedRows.Select(row => row.RowNumber), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
            Assert.That(result.FailedRows.Single(row => row.RowNumber == 6).Errors.Single(), Does.Contain("greater than zero"));
            Assert.That(result.FailedRows.Single(row => row.RowNumber == 7).Errors.Single(), Does.Contain("future"));
        }
    }

    [Test]
    public async Task Import_WhenTheAiProviderFails_StoresExpensesAsUncategorized()
    {
        Factory.ChatClient.IsUnavailable = true;

        var result = await ImportSampleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ImportedCount, Is.EqualTo(30));
            Assert.That(result.UncategorizedCount, Is.EqualTo(30));
            Assert.That(result.Expenses.All(expense => expense.Category == DefaultCategories.Uncategorized), Is.True);
            Assert.That(result.Expenses.All(expense => expense.ClassificationSource == ClassificationSource.Fallback), Is.True);
        }
    }

    [Test]
    public async Task Import_NonCsvFile_ReturnsValidationProblem()
    {
        using var response = await PostFileAsync("expenses.txt", Encoding.UTF8.GetBytes("hello"), "text/plain");

        var problem = await ReadAsync<HttpValidationProblemDetails>(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem.Errors, Does.ContainKey("file"));
        }
    }

    [Test]
    public async Task Import_FileWithoutRequiredColumns_ReturnsProblemDetails()
    {
        using var response = await PostFileAsync("expenses.csv", Encoding.UTF8.GetBytes("Date,Concept\n2026-09-01,Coffee"));

        var problem = await ReadAsync<ProblemDetails>(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem.Title, Is.EqualTo("Invalid import file."));
            Assert.That(problem.Detail, Does.Contain("Missing required columns: Description, Amount"));
        }
    }
}
