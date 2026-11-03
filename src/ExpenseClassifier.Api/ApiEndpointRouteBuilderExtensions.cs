using System.Net.Mime;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

namespace ExpenseClassifier.Api;

internal static class ApiEndpointRouteBuilderExtensions
{
    private const string ScalarPath = "/scalar";

    private static readonly JsonSerializerOptions HealthSerializerOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapApiDocumentation(this IEndpointRouteBuilder app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(ScalarPath, options => options.WithTitle("AI Expense Classifier API"));
        app.MapGet("/", () => Results.Redirect(ScalarPath)).ExcludeFromDescription();

        return app;
    }

    public static IEndpointRouteBuilder MapApiHealthChecks(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteHealthReportAsync });

        return app;
    }

    private static Task WriteHealthReportAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = MediaTypeNames.Application.Json;

        var payload = new
        {
            Status = report.Status.ToString(),
            Duration = report.TotalDuration,
            Checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString()),
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(payload, HealthSerializerOptions));
    }
}
