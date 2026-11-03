using Microsoft.Extensions.Options;

namespace ExpenseClassifier.Infrastructure.Ai;

internal sealed class AiOptionsValidator : IValidateOptions<AiOptions>
{
    public ValidateOptionsResult Validate(string? name, AiOptions options)
    {
        var failures = new List<string>();

        if (RequiresEndpoint(options.Provider) && !options.HasEndpoint)
        {
            failures.Add($"'{AiOptions.SectionName}:Endpoint' is required for the {options.Provider} provider.");
        }

        if (options.HasEndpoint && options.EndpointUri is null)
        {
            failures.Add($"'{AiOptions.SectionName}:Endpoint' must be an absolute URL.");
        }

        if (RequiresApiKey(options.Provider) && string.IsNullOrWhiteSpace(options.ApiKey))
        {
            failures.Add($"'{AiOptions.SectionName}:ApiKey' is required for the {options.Provider} provider.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool RequiresEndpoint(AiProvider provider) => provider is AiProvider.Ollama or AiProvider.AzureOpenAI;

    private static bool RequiresApiKey(AiProvider provider) => provider is AiProvider.OpenAI or AiProvider.AzureOpenAI;
}
