using System.Net.Http.Json;

namespace FirstChatbot.Services;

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