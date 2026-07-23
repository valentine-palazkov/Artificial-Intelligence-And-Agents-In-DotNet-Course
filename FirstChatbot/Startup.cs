using System.ClientModel;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FirstChatbot.Chatbots;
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

public class WeatherApiService(HttpClient httpClient) : IWeatherService
{
    public async Task<string> GetWeather(string city)
    {
        var cityUrl = Uri.EscapeDataString(city);
        const string apiKey = "5882f46d5c05458eb4c125505262307";
        var url = $"http://api.weatherapi.com/v1/current.json?key={apiKey}&q={cityUrl}&aqi=no";

        try
        {
            var result = await httpClient.GetFromJsonAsync<WeatherResponse>(url);
            return result != null
                ? result.Current.Condition.Text
                : "I don't know the weather for that city.";
        }
        catch(Exception exception)
        {
            return $"Error fetching weather data: {exception.Message}";
        }
    }
}

public class WeatherResponse
{
    [JsonPropertyName("current")]
    public Current Current { get; set; } = null!;
}

public class Current
{
    [JsonPropertyName("condition")]
    public Condition Condition { get; set; } = null!;
}

public class Condition
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = null!;
}