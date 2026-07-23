using System.Text.Json.Serialization;

namespace FirstChatbot.Services;

public class Condition
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = null!;
}