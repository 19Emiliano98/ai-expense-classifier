using System.Globalization;

namespace ExpenseClassifier.Web.Api.Models;

public sealed record ExpenseFilter(string? Category = null, DateOnly? From = null, DateOnly? To = null)
{
    private const string DateFormat = "yyyy-MM-dd";

    public static ExpenseFilter None { get; } = new();

    public IEnumerable<KeyValuePair<string, string?>> ToQueryParameters()
    {
        if (!string.IsNullOrWhiteSpace(Category))
        {
            yield return new("category", Category);
        }

        if (From is { } from)
        {
            yield return new("from", from.ToString(DateFormat, CultureInfo.InvariantCulture));
        }

        if (To is { } to)
        {
            yield return new("to", to.ToString(DateFormat, CultureInfo.InvariantCulture));
        }
    }
}

public sealed record ExpenseQuery(ExpenseFilter Filter, int Page = 1, int PageSize = ExpenseQuery.DefaultPageSize)
{
    public const int DefaultPageSize = 15;

    public IEnumerable<KeyValuePair<string, string?>> ToQueryParameters() =>
        Filter.ToQueryParameters()
            .Append(new("page", Page.ToString(CultureInfo.InvariantCulture)))
            .Append(new("pageSize", PageSize.ToString(CultureInfo.InvariantCulture)));
}
