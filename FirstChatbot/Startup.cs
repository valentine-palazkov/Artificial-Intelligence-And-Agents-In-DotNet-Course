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
            var chatClient = new OpenAI.Chat.ChatClient(lmSettings.Model,
                    new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
                    {
                        Endpoint = lmSettings.Endpoint
                    }).AsIChatClient();

            return chatClient.AsBuilder()
                .ConfigureOptions(o =>
                {
                    o.MaxOutputTokens = 2000;
                    o.Temperature = 0.7f;
                })
                .Use(async (messages,
                    options,
                    next,
                    cancellationToken) =>
                {
                    // Console.WriteLine();
                    // Console.ForegroundColor = ConsoleColor.Green;
                    // Console.WriteLine("Thinking...");
                    // Console.ResetColor();
                    
                    await next(messages, options, cancellationToken);

                    // Console.WriteLine();
                    // Console.ForegroundColor = ConsoleColor.Green;
                    // Console.WriteLine("Done thinking.");
                    // Console.ResetColor();
                })
                .Build();
        });
    }
}