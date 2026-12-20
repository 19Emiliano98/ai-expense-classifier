using ExpenseClassifier.Web.Api.Models;
using ExpenseClassifier.Web.Components.Pages;
using ExpenseClassifier.Web.Tests.TestData;

namespace ExpenseClassifier.Web.Tests.Pages;

[TestFixture]
public sealed class ExpensesTests : ComponentTestBase
{
    [SetUp]
    public void GivenCategories() =>
        Api.GetCategoriesAsync(Arg.Any<CancellationToken>()).Returns(WebTestData.Categories);

    [Test]
    public void Render_ListsTheExpensesWithTheirCategory()
    {
        GivenExpenses(WebTestData.Expense(), WebTestData.Expense("Uber ride", "Transport"));

        var page = Context.Render<Expenses>();

        page.WaitForAssertion(() =>
        {
            var selects = page.FindAll("select.category-select");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(selects, Has.Count.EqualTo(2));
                Assert.That(selects[1].GetAttribute("value"), Is.EqualTo("Transport"));
                Assert.That(selects[1].ClassList, Does.Contain("category-transport"));
            }
        });
    }

    [Test]
    public void ChangingTheCategory_SavesItAndMarksTheExpenseAsManual()
    {
        var expense = WebTestData.Expense("Birthday gift", "Food");
        GivenExpenses(expense);
        Api.UpdateCategoryAsync(expense.Id, "Shopping", Arg.Any<CancellationToken>())
            .Returns(expense with { Category = "Shopping", ClassificationSource = ClassificationSource.Manual });

        var page = Context.Render<Expenses>();
        page.WaitForElement("select.category-select").Change("Shopping");

        page.WaitForAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(page.Find(".alert-success").TextContent, Does.Contain("\"Birthday gift\" is now Shopping."));
                Assert.That(page.Find(".source-badge").TextContent, Is.EqualTo("Manual"));
            }
        });
    }

    [Test]
    public void ApplyingAFilter_RequestsTheFirstPageWithThatFilter()
    {
        GivenExpenses(WebTestData.Expense());

        var page = Context.Render<Expenses>();
        page.WaitForElement(".filter-bar select").Change("Health");
        page.Find(".filter-bar").Submit();

        page.WaitForAssertion(() =>
            Api.Received(1).GetExpensesAsync(
                Arg.Is<ExpenseQuery>(query => query.Filter.Category == "Health" && query.Page == 1),
                Arg.Any<CancellationToken>()));
    }

    private void GivenExpenses(params Expense[] expenses) =>
        Api.GetExpensesAsync(Arg.Any<ExpenseQuery>(), Arg.Any<CancellationToken>()).Returns(WebTestData.Page(expenses));
}
