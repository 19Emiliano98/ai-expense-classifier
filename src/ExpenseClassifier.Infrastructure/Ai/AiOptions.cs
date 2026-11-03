using System.ComponentModel.DataAnnotations;

namespace ExpenseClassifier.Infrastructure.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public AiProvider Provider { get; init; } = AiProvider.Ollama;

    [Required]
    public string Model { get; init; } = "llama3.2";

    public string? Endpoint { get; init; }

    public string? ApiKey { get; init; }

    public Uri? EndpointUri => Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) ? uri : null;

    public bool HasEndpoint => !string.IsNullOrWhiteSpace(Endpoint);

    [Range(1, 200)]
    public int BatchSize { get; init; } = 20;

    [Range(typeof(TimeSpan), "00:00:01", "00:30:00")]
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromMinutes(2);
}
