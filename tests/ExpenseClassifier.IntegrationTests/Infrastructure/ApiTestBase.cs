using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExpenseClassifier.Application.Expenses.Import;

namespace ExpenseClassifier.IntegrationTests.Infrastructure;

public abstract class ApiTestBase
{
    protected const string SampleFile = "expenses.csv";
    protected const string SampleFileWithErrors = "expenses-with-errors.csv";

    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected ExpenseApiFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public void StartApi()
    {
        Factory = new ExpenseApiFactory(IntegrationTests.MySqlEnvironment.ConnectionString);
        Client = Factory.CreateClient();
    }

    [OneTimeTearDown]
    public async Task StopApiAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
    }

    [SetUp]
    public Task ResetStateAsync() => Factory.ResetStateAsync();

    protected static string SamplePath(string fileName) => Path.Combine(AppContext.BaseDirectory, "TestData", fileName);

    protected Task<HttpResponseMessage> PostFileAsync(string fileName, byte[] content, string contentType = "text/csv")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var form = new MultipartFormDataContent { { file, "file", fileName } };

        return Client.PostAsync("/api/expenses/import", form);
    }

    protected async Task<ImportExpensesResult> ImportSampleAsync(string fileName = SampleFile)
    {
        using var response = await PostFileAsync(fileName, await File.ReadAllBytesAsync(SamplePath(fileName)));
        response.EnsureSuccessStatusCode();

        return await ReadAsync<ImportExpensesResult>(response);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(JsonOptions)
            ?? throw new InvalidOperationException($"The response body could not be read as {typeof(T).Name}.");
}
