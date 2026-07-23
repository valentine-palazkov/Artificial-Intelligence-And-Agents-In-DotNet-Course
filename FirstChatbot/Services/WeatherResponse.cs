using System.Text.Json.Serialization;

namespace FirstChatbot.Services;

public class WeatherResponse
{
    [JsonPropertyName("current")]
    public Current Current { get; set; } = null!;
}