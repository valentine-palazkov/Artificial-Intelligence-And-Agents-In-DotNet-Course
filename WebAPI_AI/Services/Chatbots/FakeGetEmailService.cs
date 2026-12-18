using System.ComponentModel;

namespace WebAPI_AI.Services.Chatbots;

/// <summary>
/// A simple service that simulates retrieving a person's email address based on their name. This service is intended for demonstration purposes and does not perform any real email lookups.
/// </summary>
internal class FakeGetEmailService
{
    [Description("Gets a person's email address.")]
    public string GetEmail([Description("Person name")] string name) => $"{name}@example.com";
}