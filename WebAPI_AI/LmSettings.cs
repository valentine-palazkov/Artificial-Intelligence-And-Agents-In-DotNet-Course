namespace WebAPI_AI;

public record LmSettings
{
    public Uri Endpoint { get; init; } = null!;
    public string Model { get; init; } = null!;
    public string EmbeddingModel { get; init; } = null!;

    /// <summary>
    /// Strata does not support /v1/embeddings — a separate endpoint can be specified here (e.g. LM Studio/Ollama).
    /// </summary>
    public Uri? EmbeddingEndpoint { get; init; }
    public string ApiKey { get; init; } = null!;
    public string WeatherApiKey { get; init; } = null!;
}