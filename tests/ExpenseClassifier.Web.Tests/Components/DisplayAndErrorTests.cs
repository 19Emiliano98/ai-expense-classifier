using System.Net;
using ExpenseClassifier.Web.Api;
using ExpenseClassifier.Web.Components;

namespace ExpenseClassifier.Web.Tests.Components;

[TestFixture]
public sealed class DisplayAndErrorTests
{
    [TestCase(512, "512 B")]
    [TestCase(2048, "2 KB")]
    [TestCase(5 * 1024 * 1024, "5 MB")]
    public void FileSize_UsesTheMostReadableUnit(long bytes, string expected)
    {
        Assert.That(Display.FileSize(bytes), Is.EqualTo(expected));
    }

    [Test]
    public void AmountAndPercent_UseAStableFormat()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Display.Amount(1156.14m), Is.EqualTo("1,156.14"));
            Assert.That(Display.Percent(0.2349m), Is.EqualTo("23.5%"));
        }
    }

    [Test]
    public void ApiError_FromApiException_KeepsTheApiMessageAndDetails()
    {
        var error = ApiError.From(new ApiException(HttpStatusCode.BadRequest, "Invalid import file.", ["Missing column"]));

        Assert.That(error, Is.EqualTo(new ApiError("Invalid import file.", ["Missing column"])).Using<ApiError>(SameError));
    }

    [Test]
    public void ApiError_FromConnectionFailure_ExplainsThatTheApiIsDown()
    {
        var error = ApiError.From(new HttpRequestException("Connection refused"));

        Assert.That(error.Message, Does.Contain("not reachable"));
    }

    [TestCase("Food", "category-food")]
    [TestCase("uncategorized", "category-uncategorized")]
    [TestCase("Travel", "category-other")]
    public void CategoryStyle_MapsEveryCategoryToAColor(string category, string expectedClass)
    {
        Assert.That(CategoryStyle.CssClassFor(category), Is.EqualTo(expectedClass));
    }

    private static bool SameError(ApiError actual, ApiError expected) =>
        actual.Message == expected.Message && actual.Details.SequenceEqual(expected.Details);
}
