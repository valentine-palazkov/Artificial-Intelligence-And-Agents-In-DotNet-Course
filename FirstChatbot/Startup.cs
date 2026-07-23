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
        serviceCollection.AddTransient<IWeatherService, FakeWeatherService>();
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
                .UseFunctionInvocation()
                .Build();
        });
    }
}

public static class Tools
{
    public static IEnumerable<AITool> GetTools(this IServiceProvider sp)
    {
        var weatherService = sp.GetRequiredService<IWeatherService>();
        yield return AIFunctionFactory.Create(weatherService.GetWeather,
            new AIFunctionFactoryOptions
            {
                Name = "get_weather",
                Description = "Get the current weather for a given city.",
            });
    }
}

public interface IWeatherService
{
    Task<string> GetWeather(string city);
}

public class FakeWeatherService : IWeatherService
{
    public Task<string> GetWeather(string city)
    {
        return Task.FromResult(city.ToLower() switch
        {
            "santo domingo" => "Sunny, 32C",
            "new york" => "Cloudy, 10C",
            "london" => "Rainy, 8C",
            _ => "I don't know the weather for that city."
        });
    }
}