using System.Net;
using ExpenseClassifier.Application.Categories;
using ExpenseClassifier.Application.Common.Models;
using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Application.Expenses.Summary;
using ExpenseClassifier.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace ExpenseClassifier.IntegrationTests;

[TestFixture]
public sealed class QueryExpensesTests : ApiTestBase
{
    [Test]
    public async Task GetExpenses_ReturnsPagesOrderedByMostRecentDate()
    {
        await ImportSampleAsync();

        var page = await GetAsync<PagedResult<ExpenseDto>>("/api/expenses?page=2&pageSize=10");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.TotalCount, Is.EqualTo(30));
            Assert.That(page.TotalPages, Is.EqualTo(3));
            Assert.That(page.Items, Has.Count.EqualTo(10));
            Assert.That(page.Items.Select(expense => expense.Date), Is.Ordered.Descending);
        }
    }

    [Test]
    public async Task GetExpenses_FiltersByCategoryCaseInsensitivelyAndDateRange()
    {
        await ImportSampleAsync();

        var page = await GetAsync<PagedResult<ExpenseDto>>("/api/expenses?category=food&from=2026-09-10&to=2026-09-20");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(expense => expense.Description), Is.EquivalentTo(new[]
            {
                "Dinner at an Italian restaurant",
                "Bakery bread and pastries",
            }));
            Assert.That(page.Items.All(expense => expense.Category == "Food"), Is.True);
        }
    }

    [Test]
    public async Task GetExpenses_WithInvalidPageSize_ReturnsValidationProblem()
    {
        using var response = await Client.GetAsync("/api/expenses?pageSize=500");

        var problem = await ReadAsync<HttpValidationProblemDetails>(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem.Errors, Does.ContainKey("PageSize"));
        }
    }

    [Test]
    public async Task GetSummary_ReturnsTheTotalPerCategory()
    {
        var imported = await ImportSampleAsync();

        var summary = await GetAsync<ExpenseSummaryDto>("/api/expenses/summary");

        var expectedTotals = imported.Expenses
            .GroupBy(expense => expense.Category)
            .ToDictionary(group => group.Key, group => group.Sum(expense => expense.Amount));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.TotalAmount, Is.EqualTo(imported.Expenses.Sum(expense => expense.Amount)));
            Assert.That(summary.ExpenseCount, Is.EqualTo(30));
            Assert.That(summary.Categories.ToDictionary(category => category.Category, category => category.TotalAmount), Is.EquivalentTo(expectedTotals));
            Assert.That(summary.Categories.Sum(category => category.Share), Is.EqualTo(1m).Within(0.001m));
        }
    }

    [Test]
    public async Task GetCategories_ReturnsTheSeededCategories()
    {
        var categories = await GetAsync<IReadOnlyList<CategoryDto>>("/api/categories");

        Assert.That(categories.Select(category => category.Name), Is.EqualTo(new[]
        {
            "Food", "Transport", "Services", "Entertainment", "Health", "Shopping", "Other", "Uncategorized",
        }));
    }

    [Test]
    public async Task Health_ReportsHealthyDatabase()
    {
        using var response = await Client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("\"status\":\"Healthy\""));
        }
    }

    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await Client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await ReadAsync<T>(response);
    }
}
