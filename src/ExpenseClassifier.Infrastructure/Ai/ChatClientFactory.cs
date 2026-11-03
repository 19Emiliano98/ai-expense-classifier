using System.ClientModel;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

namespace ExpenseClassifier.Infrastructure.Ai;

internal static class ChatClientFactory
{
    private const string AzureOpenAIPath = "openai/v1/";

    public static IChatClient Create(AiOptions options, HttpClient httpClient) => options.Provider switch
    {
        AiProvider.Ollama => CreateOllama(options, httpClient),
        AiProvider.OpenAI => CreateOpenAI(options, options.EndpointUri),
        AiProvider.AzureOpenAI => CreateOpenAI(options, new Uri(RequireEndpoint(options), AzureOpenAIPath)),
        _ => throw new InvalidOperationException($"Unsupported AI provider '{options.Provider}'."),
    };

    private static OllamaApiClient CreateOllama(AiOptions options, HttpClient httpClient)
    {
        httpClient.BaseAddress = RequireEndpoint(options);
        httpClient.Timeout = Timeout.InfiniteTimeSpan;

        return new OllamaApiClient(httpClient, options.Model);
    }

    private static IChatClient CreateOpenAI(AiOptions options, Uri? endpoint)
    {
        var clientOptions = new OpenAIClientOptions();

        if (endpoint is not null)
        {
            clientOptions.Endpoint = endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(options.ApiKey!), clientOptions)
            .GetChatClient(options.Model)
            .AsIChatClient();
    }

    private static Uri RequireEndpoint(AiOptions options) =>
        options.EndpointUri ?? throw new InvalidOperationException($"An absolute endpoint is required for the {options.Provider} provider.");
}
