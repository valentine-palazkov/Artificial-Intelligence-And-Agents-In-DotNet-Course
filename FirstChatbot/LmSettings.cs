namespace FirstChatbot;

public record LmSettings
{
    public Uri Endpoint { get; init; }
    public string Model { get; init; }
    public string ApiKey { get; init; }
}