using ExpenseClassifier.Infrastructure.Ai;
using OllamaSharp;

namespace ExpenseClassifier.UnitTests.Infrastructure.Ai;

[TestFixture]
public sealed class AiConfigurationTests
{
    private readonly AiOptionsValidator _validator = new();

    [TestCase(AiProvider.Ollama, "http://localhost:11434", null)]
    [TestCase(AiProvider.OpenAI, null, "test-key")]
    [TestCase(AiProvider.OpenAI, "", "test-key")]
    [TestCase(AiProvider.AzureOpenAI, "https://my-resource.openai.azure.com/", "test-key")]
    public void Validate_WithCompleteProviderSettings_Succeeds(AiProvider provider, string? endpoint, string? apiKey)
    {
        var options = new AiOptions { Provider = provider, Endpoint = endpoint, ApiKey = apiKey };

        Assert.That(_validator.Validate(null, options).Succeeded, Is.True);
    }

    [TestCase(AiProvider.Ollama, "Endpoint")]
    [TestCase(AiProvider.OpenAI, "ApiKey")]
    [TestCase(AiProvider.AzureOpenAI, "Endpoint")]
    [TestCase(AiProvider.AzureOpenAI, "ApiKey")]
    public void Validate_WithMissingProviderSettings_Fails(AiProvider provider, string missingSetting)
    {
        var result = _validator.Validate(null, new AiOptions { Provider = provider });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Failed, Is.True);
            Assert.That(result.FailureMessage, Does.Contain($"Ai:{missingSetting}"));
        }
    }

    [Test]
    public void Validate_WithRelativeEndpoint_Fails()
    {
        var result = _validator.Validate(null, new AiOptions { Provider = AiProvider.Ollama, Endpoint = "ollama-host/api" });

        Assert.That(result.FailureMessage, Does.Contain("must be an absolute URL"));
    }

    [Test]
    public void ChatClientFactory_ForOllama_CreatesAnOllamaClientPointingToTheEndpoint()
    {
        using var httpClient = new HttpClient();
        var options = new AiOptions { Provider = AiProvider.Ollama, Endpoint = "http://ollama:11434" };

        using var client = ChatClientFactory.Create(options, httpClient);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(client, Is.InstanceOf<OllamaApiClient>());
            Assert.That(httpClient.BaseAddress, Is.EqualTo(new Uri("http://ollama:11434")));
        }
    }

    [TestCase(AiProvider.OpenAI, null)]
    [TestCase(AiProvider.AzureOpenAI, "https://my-resource.openai.azure.com/")]
    public void ChatClientFactory_ForOpenAIProviders_CreatesAChatClient(AiProvider provider, string? endpoint)
    {
        using var httpClient = new HttpClient();
        var options = new AiOptions { Provider = provider, Model = "gpt-4o-mini", ApiKey = "test-key", Endpoint = endpoint };

        using var client = ChatClientFactory.Create(options, httpClient);

        Assert.That(client, Is.Not.InstanceOf<OllamaApiClient>());
    }
}
