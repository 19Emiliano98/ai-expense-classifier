using ExpenseClassifier.Web.Api;

namespace ExpenseClassifier.Web.Components;

public sealed record ApiError(string Message, IReadOnlyList<string> Details)
{
    public static ApiError From(Exception exception) => exception switch
    {
        ApiException api => new ApiError(api.Message, api.Details),
        HttpRequestException => new ApiError("The API is not reachable. Make sure it is running.", [exception.Message]),
        TaskCanceledException => new ApiError("The API took too long to answer. Please try again.", []),
        _ => new ApiError("Something went wrong while talking to the API.", [exception.Message]),
    };
}
