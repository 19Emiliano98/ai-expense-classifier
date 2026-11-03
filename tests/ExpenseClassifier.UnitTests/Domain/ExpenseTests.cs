using ExpenseClassifier.Domain.Common;
using ExpenseClassifier.Domain.Expenses;
using ExpenseClassifier.UnitTests.TestData;

namespace ExpenseClassifier.UnitTests.Domain;

[TestFixture]
public sealed class ExpenseTests
{
    [Test]
    public void Create_WithValidData_NormalizesDescriptionAndAmount()
    {
        var expense = TestExpenses.Create(description: "  Uber ride  ", amount: 12.345m, category: TestCategories.Transport);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expense.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(expense.Description, Is.EqualTo("Uber ride"));
            Assert.That(expense.Amount, Is.EqualTo(12.35m));
            Assert.That(expense.CategoryId, Is.EqualTo(TestCategories.Transport.Id));
            Assert.That(expense.ImportedAt, Is.EqualTo(TestExpenses.Now));
        }
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_WithBlankDescription_Throws(string description)
    {
        var exception = Assert.Throws<DomainException>(() => TestExpenses.Create(description: description));

        Assert.That(exception.Message, Does.Contain("description is required"));
    }

    [Test]
    public void Create_WithTooLongDescription_Throws()
    {
        var description = new string('a', Expense.MaxDescriptionLength + 1);

        Assert.Throws<DomainException>(() => TestExpenses.Create(description: description));
    }

    [TestCase(0)]
    [TestCase(-15.5)]
    public void Create_WithNonPositiveAmount_Throws(decimal amount)
    {
        var exception = Assert.Throws<DomainException>(() => TestExpenses.Create(amount: amount));

        Assert.That(exception.Message, Does.Contain("greater than zero"));
    }

    [Test]
    public void Create_WithFutureDate_Throws()
    {
        var tomorrow = DateOnly.FromDateTime(TestExpenses.Now.UtcDateTime).AddDays(1);

        Assert.Throws<DomainException>(() => TestExpenses.Create(date: tomorrow));
    }

    [Test]
    public void ApplyAiClassification_AssignsCategoryAndMarksAsAi()
    {
        var expense = TestExpenses.Create();

        expense.ApplyAiClassification(TestCategories.Food);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expense.Category, Is.SameAs(TestCategories.Food));
            Assert.That(expense.ClassificationSource, Is.EqualTo(ClassificationSource.Ai));
        }
    }

    [Test]
    public void ChangeCategory_AssignsCategoryAndMarksAsManual()
    {
        var expense = TestExpenses.Create();

        expense.ChangeCategory(TestCategories.Health);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expense.CategoryId, Is.EqualTo(TestCategories.Health.Id));
            Assert.That(expense.IsManuallyClassified, Is.True);
        }
    }

    [Test]
    public void ApplyAiClassification_AfterManualCorrection_Throws()
    {
        var expense = TestExpenses.Create();
        expense.ChangeCategory(TestCategories.Health);

        Assert.Throws<DomainException>(() => expense.ApplyAiClassification(TestCategories.Food));
    }
}
