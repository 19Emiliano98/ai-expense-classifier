using System.Text.Json.Serialization;
using ExpenseClassifier.Api.ErrorHandling;
using ExpenseClassifier.Infrastructure.Persistence;

namespace ExpenseClassifier.Api;

internal static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}");

        services.AddExceptionHandler<ApplicationExceptionHandler>();
        services.AddExceptionHandler<UnhandledExceptionHandler>();

        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "AI Expense Classifier API";
            document.Info.Description = "Imports expenses from CSV files, classifies them with an LLM and exports Excel reports.";
            return Task.CompletedTask;
        }));

        services.AddHealthChecks().AddDbContextCheck<ExpenseDbContext>("database");

        return services;
    }
}
