namespace WebAPI_AI;

public record LmSettings
{
    public Uri Endpoint { get; init; } = null!;
    public string Model { get; init; } = null!;
    public string EmbeddingModel { get; init; } = null!;
    public string ApiKey { get; init; } = null!;
    public string WeatherApiKey { get; init; } = null!;
}