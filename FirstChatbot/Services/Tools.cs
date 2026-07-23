using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace FirstChatbot.Services;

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