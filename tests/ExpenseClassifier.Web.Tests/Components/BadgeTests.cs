using ExpenseClassifier.Web.Api.Models;
using ExpenseClassifier.Web.Components.Common;

namespace ExpenseClassifier.Web.Tests.Components;

[TestFixture]
public sealed class BadgeTests : ComponentTestBase
{
    [TestCase(ClassificationSource.Ai, "AI", "source-ai")]
    [TestCase(ClassificationSource.Fallback, "Fallback", "source-fallback")]
    [TestCase(ClassificationSource.Manual, "Manual", "source-manual")]
    public void SourceBadge_ShowsWhoClassifiedTheExpense(ClassificationSource source, string label, string cssClass)
    {
        var badge = Context.Render<SourceBadge>(parameters => parameters.Add(p => p.Source, source)).Find("span");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(badge.TextContent, Is.EqualTo(label));
            Assert.That(badge.ClassList, Does.Contain(cssClass));
        }
    }

    [Test]
    public void CategoryBadge_UsesTheCategoryColor()
    {
        var badge = Context.Render<CategoryBadge>(parameters => parameters.Add(p => p.Category, "Health")).Find("span");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(badge.TextContent, Is.EqualTo("Health"));
            Assert.That(badge.ClassList, Does.Contain("category-health"));
        }
    }
}
