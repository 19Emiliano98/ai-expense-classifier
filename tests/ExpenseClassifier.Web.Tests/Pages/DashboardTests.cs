using ExpenseClassifier.Web.Api.Models;
using ExpenseClassifier.Web.Components.Pages;

namespace ExpenseClassifier.Web.Tests.Pages;

[TestFixture]
public sealed class DashboardTests : ComponentTestBase
{
    [Test]
    public void Render_ShowsTotalsAndOneRowPerCategory()
    {
        Api.GetSummaryAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>()).Returns(new ExpenseSummary(
            1156.14m,
            30,
            [
                new CategorySummary("Services", 6, 271.53m, 0.2349m),
                new CategorySummary("Food", 7, 205.70m, 0.1779m),
            ]));

        var page = Context.Render<Dashboard>();

        page.WaitForAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(page.Find(".stat-value").TextContent, Is.EqualTo("1,156.14"));
                Assert.That(page.FindAll(".breakdown-row"), Has.Count.EqualTo(2));
                Assert.That(page.Find(".breakdown-fill").GetAttribute("style"), Does.Contain("width: 23.49%"));
                Assert.That(page.Markup, Does.Contain("Services").And.Contain("23.5%"));
            }
        });
    }

    [Test]
    public void Render_WithoutExpenses_InvitesToImportACsv()
    {
        Api.GetSummaryAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>()).Returns(new ExpenseSummary(0, 0, []));

        var page = Context.Render<Dashboard>();

        page.WaitForAssertion(() => Assert.That(page.Find(".empty-state a").GetAttribute("href"), Is.EqualTo("import")));
    }

    [Test]
    public void Render_WhenTheApiIsDown_ShowsAnError()
    {
        Api.GetSummaryAsync(Arg.Any<ExpenseFilter>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ExpenseSummary>(new HttpRequestException("Connection refused")));

        var page = Context.Render<Dashboard>();

        page.WaitForAssertion(() => Assert.That(page.Find(".alert-error").TextContent, Does.Contain("not reachable")));
    }
}
