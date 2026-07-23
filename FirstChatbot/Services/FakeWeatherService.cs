namespace FirstChatbot.Services;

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