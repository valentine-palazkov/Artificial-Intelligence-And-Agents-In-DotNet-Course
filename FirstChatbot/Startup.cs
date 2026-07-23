using System.ClientModel;
using FirstChatbot.Chatbots;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

namespace FirstChatbot;

public static class Startup
{
    public static void ConfigureServices(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddScoped<GenericChatBot>();
        serviceCollection.AddSingleton<LmSettings>(_ => LmSettingsExtensions.Load());
        serviceCollection.AddChatClient(sp =>
        {
            var lmSettings = sp.GetRequiredService<LmSettings>();
            IChatClient client = new OpenAI.Chat.ChatClient(lmSettings.Model, new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
            {
                Endpoint = lmSettings.Endpoint
            }).AsIChatClient();
            return client;
        });
    }
}