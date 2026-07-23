using System.ComponentModel;

namespace FirstChatbot.Services;

public class FakeGetEmailService
{
    [Description("Gets the email of a person")]
    public string GetEmail([Description("Name of the person")] string name)
        => $"{name.ToLowerInvariant()}@example.com";
}