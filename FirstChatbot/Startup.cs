using System.ClientModel;
using FirstChatbot.Chatbots;
using FirstChatbot.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

namespace FirstChatbot;

public static class Startup
{
    public static void ConfigureServices(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddTransient<IWeatherService, WeatherApiService>();
        serviceCollection.AddHttpClient();
        serviceCollection.AddTransient<EvaluateWeatherConditions>();
        serviceCollection.AddTransient<FakeGetEmailService>();
        serviceCollection.AddTransient<FakeSendEmailService>();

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
                    o.Tools = [.. sp.GetTools()];
                })
                .UseFunctionInvocation(null, c =>
                {
                    c.IncludeDetailedErrors = true;
                })
                .Use(async (messages,
                    options,
                    next,
                    cancellationToken) =>
                {
                    await next(messages, options, cancellationToken);
                })
                .Build();
        });
    }
}