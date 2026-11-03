using ExpenseClassifier.Application.Common.Exceptions;
using ExpenseClassifier.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseClassifier.Api.ErrorHandling;

internal sealed class ApplicationExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (ToProblemDetails(exception) is not { } problemDetails)
        {
            return false;
        }

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception,
        });
    }

    private static ProblemDetails? ToProblemDetails(Exception exception) => exception switch
    {
        RequestValidationException validation => new HttpValidationProblemDetails(ToDictionary(validation.Errors))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
        },
        InvalidImportFileException invalidFile => Problem(StatusCodes.Status400BadRequest, "Invalid import file.", invalidFile.Message),
        NotFoundException notFound => Problem(StatusCodes.Status404NotFound, "Resource not found.", notFound.Message),
        DomainException domain => Problem(StatusCodes.Status422UnprocessableEntity, "Business rule violation.", domain.Message),
        BadHttpRequestException badRequest => Problem(badRequest.StatusCode, "Invalid request.", badRequest.Message),
        _ => null,
    };

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static Dictionary<string, string[]> ToDictionary(IReadOnlyDictionary<string, string[]> errors) =>
        errors.ToDictionary(entry => entry.Key, entry => entry.Value);
}
