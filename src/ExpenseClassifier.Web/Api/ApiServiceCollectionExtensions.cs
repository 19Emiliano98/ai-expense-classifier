using Microsoft.Extensions.Options;

namespace ExpenseClassifier.Web.Api;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddExpenseApiClient(this IServiceCollection services)
    {
        services.AddOptions<ApiOptions>()
            .BindConfiguration(ApiOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IExpenseApiClient, ExpenseApiClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<ApiOptions>>().Value;
            client.BaseAddress = options.BaseUrl;
            client.Timeout = options.Timeout;
        });

        return services;
    }
}
