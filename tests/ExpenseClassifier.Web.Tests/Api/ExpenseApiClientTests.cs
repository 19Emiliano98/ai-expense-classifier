using System.Net;
using System.Net.Http.Headers;
using ExpenseClassifier.Web.Api;
using ExpenseClassifier.Web.Api.Models;

namespace ExpenseClassifier.Web.Tests.Api;

[TestFixture]
public sealed class ExpenseApiClientTests
{
    private const string ExpenseJson =
        """{"id":"0199d0c4-7a51-7c2e-9a51-3f7a2c1e8b10","date":"2026-09-01","description":"Weekly groceries","amount":54.20,"category":"Food","classificationSource":"Manual","importedAt":"2026-10-10T19:45:12+00:00"}""";

    [Test]
    public async Task GetExpensesAsync_SendsFiltersAndPagingAsQueryString()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK,
            $$"""{"items":[{{ExpenseJson}}],"page":2,"pageSize":15,"totalCount":16,"totalPages":2,"hasNextPage":false}""");
        var filter = new ExpenseFilter("Food", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30));

        var page = await CreateClient(handler).GetExpensesAsync(new ExpenseQuery(filter, Page: 2), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Request?.RequestUri?.PathAndQuery,
                Is.EqualTo("/api/expenses?category=Food&from=2026-09-01&to=2026-09-30&page=2&pageSize=15"));
            Assert.That(page.Items.Single().ClassificationSource, Is.EqualTo(ClassificationSource.Manual));
            Assert.That(page.TotalPages, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task ImportAsync_PostsTheFileAsMultipartForm()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK,
            $$"""{"totalRows":1,"importedCount":1,"failedCount":0,"classifiedByAiCount":1,"uncategorizedCount":0,"failedRows":[],"expenses":[{{ExpenseJson}}]}""");
        using var content = new MemoryStream("Date,Description,Amount\n2026-09-01,Groceries,10"u8.ToArray());

        var result = await CreateClient(handler).ImportAsync(content, "expenses.csv", CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Request?.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(handler.Request?.RequestUri?.AbsolutePath, Is.EqualTo("/api/expenses/import"));
            Assert.That(handler.RequestBody, Does.Contain("name=file").And.Contain("filename=expenses.csv").And.Contain("Groceries"));
            Assert.That(result.ImportedCount, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task UpdateCategoryAsync_SendsTheNewCategoryAsJson()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, ExpenseJson);
        var expenseId = Guid.Parse("0199d0c4-7a51-7c2e-9a51-3f7a2c1e8b10");

        var expense = await CreateClient(handler).UpdateCategoryAsync(expenseId, "Food", CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Request?.Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(handler.Request?.RequestUri?.AbsolutePath, Is.EqualTo($"/api/expenses/{expenseId}/category"));
            Assert.That(handler.RequestBody, Is.EqualTo("""{"category":"Food"}"""));
            Assert.That(expense.Category, Is.EqualTo("Food"));
        }
    }

    [Test]
    public async Task ExportAsync_ReturnsTheWorkbookWithTheServerFileName()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "xlsx-bytes", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
        {
            ConfigureResponse = response => response.Content.Headers.ContentDisposition =
                new ContentDispositionHeaderValue("attachment") { FileName = "\"expenses-20261220.xlsx\"" },
        };

        var file = await CreateClient(handler).ExportAsync(new ExpenseFilter(Category: "Food"), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Request?.RequestUri?.PathAndQuery, Is.EqualTo("/api/expenses/export?category=Food"));
            Assert.That(file.FileName, Is.EqualTo("expenses-20261220.xlsx"));
            Assert.That(file.Content, Is.EqualTo("xlsx-bytes"u8.ToArray()));
        }
    }

    [Test]
    public async Task FailedRequest_WithValidationProblem_ThrowsApiExceptionWithEveryMessage()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadRequest,
            """{"title":"One or more validation errors occurred.","status":400,"errors":{"file":["Only '.csv' files are supported."]}}""",
            "application/problem+json");

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            CreateClient(handler).GetCategoriesAsync(CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception?.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(exception?.Message, Is.EqualTo("One or more validation errors occurred."));
            Assert.That(exception?.Details, Is.EqualTo(new[] { "Only '.csv' files are supported." }));
        }
    }

    [Test]
    public async Task FailedRequest_WithoutProblemDetails_ThrowsApiExceptionWithAGenericMessage()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadGateway, "<html>Bad gateway</html>", "text/html");

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            CreateClient(handler).GetSummaryAsync(ExpenseFilter.None, CancellationToken.None));

        Assert.That(exception?.Message, Is.EqualTo("The API could not process the request."));
    }

    private static ExpenseApiClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") });
}
