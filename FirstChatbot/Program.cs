using System.ClientModel;
using FirstChatbot;
using OpenAI;
using OpenAI.Chat;

var lmSettings = LmSettingsExtensions.Load();

var client = new ChatClient(lmSettings.Model, new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
{
    Endpoint = lmSettings.Endpoint
});

var response = await client.CompleteChatAsync("what is the capital city of Dominican Republic?");

Console.WriteLine($"Response: {response.Value.Content[0].Text}");
