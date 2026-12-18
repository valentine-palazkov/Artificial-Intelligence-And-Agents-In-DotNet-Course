namespace WebAPI_AI;

public record LmSettings
{
    public Uri Endpoint { get; init; } = null!;
    public string Model { get; init; } = null!;
    public string EmbeddingModel { get; init; } = null!;
    // Strata не поддерживает /v1/embeddings — можно указать отдельный endpoint (например LM Studio/Ollama).
    public Uri? EmbeddingEndpoint { get; init; }
    public string ApiKey { get; init; } = null!;
    public string WeatherApiKey { get; init; } = null!;
}