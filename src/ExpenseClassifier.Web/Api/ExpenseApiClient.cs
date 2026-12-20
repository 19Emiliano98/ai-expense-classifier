using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExpenseClassifier.Web.Api.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace ExpenseClassifier.Web.Api;

internal sealed class ExpenseApiClient(HttpClient httpClient) : IExpenseApiClient
{
    private const string ExpensesPath = "api/expenses";
    private const string CsvContentType = "text/csv";
    private const string DefaultExportFileName = "expenses.xlsx";
    private const string DefaultExportContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    internal static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<ImportResult> ImportAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        using var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(CsvContentType);
        using var form = new MultipartFormDataContent { { file, "file", fileName } };

        using var response = await httpClient.PostAsync($"{ExpensesPath}/import", form, cancellationToken);

        return await ReadAsync<ImportResult>(response, cancellationToken);
    }

    public Task<PagedResult<Expense>> GetExpensesAsync(ExpenseQuery query, CancellationToken cancellationToken) =>
        GetAsync<PagedResult<Expense>>(QueryHelpers.AddQueryString(ExpensesPath, query.ToQueryParameters()), cancellationToken);

    public Task<ExpenseSummary> GetSummaryAsync(ExpenseFilter filter, CancellationToken cancellationToken) =>
        GetAsync<ExpenseSummary>(QueryHelpers.AddQueryString($"{ExpensesPath}/summary", filter.ToQueryParameters()), cancellationToken);

    public Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        GetAsync<IReadOnlyList<Category>>("api/categories", cancellationToken);

    public async Task<Expense> UpdateCategoryAsync(Guid expenseId, string category, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsJsonAsync(
            $"{ExpensesPath}/{expenseId}/category",
            new { category },
            SerializerOptions,
            cancellationToken);

        return await ReadAsync<Expense>(response, cancellationToken);
    }

    public async Task<ExportedFile> ExportAsync(ExpenseFilter filter, CancellationToken cancellationToken)
    {
        var uri = QueryHelpers.AddQueryString($"{ExpensesPath}/export", filter.ToQueryParameters());
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return new ExportedFile(
            await response.Content.ReadAsByteArrayAsync(cancellationToken),
            ReadFileName(response.Content.Headers.ContentDisposition),
            response.Content.Headers.ContentType?.MediaType ?? DefaultExportContentType);
    }

    private async Task<T> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<T>(SerializerOptions, cancellationToken)
            ?? throw new ApiException(response.StatusCode, "The API returned an empty response.", []);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await ApiException.FromResponseAsync(response, cancellationToken);
        }
    }

    private static string ReadFileName(ContentDispositionHeaderValue? disposition) =>
        (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"') ?? DefaultExportFileName;
}
