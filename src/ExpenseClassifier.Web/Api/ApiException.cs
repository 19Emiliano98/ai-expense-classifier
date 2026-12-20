using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseClassifier.Web.Api;

public sealed class ApiException(HttpStatusCode statusCode, string message, IReadOnlyList<string> details)
    : Exception(message)
{
    private const string FallbackMessage = "The API could not process the request.";

    public HttpStatusCode StatusCode { get; } = statusCode;

    public IReadOnlyList<string> Details { get; } = details;

    internal static async Task<ApiException> FromResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var problem = await TryReadProblemAsync(response, cancellationToken);

        return new ApiException(
            response.StatusCode,
            problem?.Detail ?? problem?.Title ?? FallbackMessage,
            [.. problem?.Errors?.SelectMany(error => error.Value) ?? []]);
    }

    private static async Task<ProblemResponse?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ExpenseApiClient.SerializerOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
}
