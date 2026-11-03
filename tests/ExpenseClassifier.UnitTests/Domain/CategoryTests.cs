using ExpenseClassifier.Domain.Categories;
using ExpenseClassifier.Domain.Common;

namespace ExpenseClassifier.UnitTests.Domain;

[TestFixture]
public sealed class CategoryTests
{
    [TestCase("food")]
    [TestCase(" FOOD ")]
    public void HasName_IgnoresCaseAndSurroundingWhitespace(string name)
    {
        var category = new Category(1, "Food");

        Assert.That(category.HasName(name), Is.True);
    }

    [Test]
    public void IsUncategorized_IsTrueOnlyForTheUncategorizedCategory()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new Category(8, DefaultCategories.Uncategorized).IsUncategorized, Is.True);
            Assert.That(new Category(1, DefaultCategories.Food).IsUncategorized, Is.False);
        }
    }

    [TestCase("")]
    [TestCase("  ")]
    public void Constructor_WithBlankName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => _ = new Category(1, name));
    }

    [Test]
    public void DefaultCategories_ContainTheExpectedNames()
    {
        var names = DefaultCategories.All.Select(category => category.Name);

        Assert.That(names, Is.EqualTo(new[]
        {
            "Food", "Transport", "Services", "Entertainment", "Health", "Shopping", "Other", "Uncategorized",
        }));
    }
}
