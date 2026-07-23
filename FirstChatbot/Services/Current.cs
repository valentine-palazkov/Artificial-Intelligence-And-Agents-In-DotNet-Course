using System.Text.Json.Serialization;

namespace FirstChatbot.Services;

public class Current
{
    [JsonPropertyName("condition")]
    public Condition Condition { get; set; } = null!;
}