using System.ClientModel;
using FirstChatbot;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

var configurationBuilder = new ConfigurationBuilder();
configurationBuilder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
var configuration = configurationBuilder.Build();
var lmSettings = configuration.GetSection("LmSettings").Get<LmSettings>();
if(lmSettings is null)
{
    throw new InvalidOperationException("LmSettings section is missing in appsettings.json");
}

var client = new ChatClient(lmSettings.Model, new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
{
    Endpoint = lmSettings.Endpoint
});

var response = await client.CompleteChatAsync("what is the capital city of Dominican Republic?");

Console.WriteLine($"Response: {response.Value.Content[0].Text}");
