using ExpenseClassifier.Application.Categories;
using ExpenseClassifier.Application.Expenses.Export;
using ExpenseClassifier.Application.Expenses.Import;
using ExpenseClassifier.Application.Expenses.Queries;
using ExpenseClassifier.Application.Expenses.Summary;
using ExpenseClassifier.Application.Expenses.UpdateCategory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ExpenseClassifier.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<ImportOptions>()
            .BindConfiguration(ImportOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ImportExpensesUseCase>();
        services.AddScoped<GetExpensesUseCase>();
        services.AddScoped<GetExpenseSummaryUseCase>();
        services.AddScoped<UpdateExpenseCategoryUseCase>();
        services.AddScoped<ExportExpensesUseCase>();
        services.AddScoped<GetCategoriesUseCase>();

        return services;
    }
}
