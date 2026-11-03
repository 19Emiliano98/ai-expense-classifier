using ExpenseClassifier.Application.Abstractions.Classification;
using ExpenseClassifier.Application.Abstractions.Excel;
using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Application.Abstractions.Persistence;
using ExpenseClassifier.Infrastructure.Ai;
using ExpenseClassifier.Infrastructure.Excel;
using ExpenseClassifier.Infrastructure.Import;
using ExpenseClassifier.Infrastructure.Persistence;
using ExpenseClassifier.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ExpenseClassifier.Infrastructure;

public static class DependencyInjection
{
    private const string OllamaHttpClientName = "ollama";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddPersistence()
            .AddAiClassification()
            .AddFileProcessing();

    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseMySQL(connectionString, mySql => mySql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention();

    private static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<ExpenseDbContext>((provider, options) =>
            ConfigureDbContext(options, provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ExpenseDbContext>());
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        return services;
    }

    private static IServiceCollection AddAiClassification(this IServiceCollection services)
    {
        services.AddOptions<AiOptions>()
            .BindConfiguration(AiOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AiOptions>, AiOptionsValidator>();
        services.AddHttpClient(OllamaHttpClientName);

        services
            .AddChatClient(provider => ChatClientFactory.Create(
                provider.GetRequiredService<IOptions<AiOptions>>().Value,
                provider.GetRequiredService<IHttpClientFactory>().CreateClient(OllamaHttpClientName)))
            .UseLogging();

        services.AddScoped<IExpenseClassifier, LlmExpenseClassifier>();

        return services;
    }

    private static IServiceCollection AddFileProcessing(this IServiceCollection services)
    {
        services.AddSingleton<IExpenseFileParser, CsvExpenseFileParser>();
        services.AddSingleton<IExcelExporter, ClosedXmlExcelExporter>();

        return services;
    }
}
