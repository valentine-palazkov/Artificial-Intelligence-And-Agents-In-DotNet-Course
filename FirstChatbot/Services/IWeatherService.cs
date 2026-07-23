namespace FirstChatbot.Services;

public interface IWeatherService
{
    Task<string> GetWeather(string city);
}