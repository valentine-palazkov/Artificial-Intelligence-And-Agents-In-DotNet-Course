using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

namespace WebAPI_AI.Services.Chatbots;

internal interface IWeatherService
{
    Task<string> GetWeather(string city);
}

public class WeatherResponse
{
    [JsonPropertyName("current")]
    public Current Current { get; set; } = default!;
}

public class Current
{
    [JsonPropertyName("condition")]
    public Condition Condition { get; set; } = default!;
}

public class Condition
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = default!;
}

internal class WeatherApiService(HttpClient httpClient, IOptionsMonitor<LmSettings> lmSettings) : IWeatherService
{
    public async Task<string> GetWeather(string city)
    {
        var apiKey = lmSettings.CurrentValue.WeatherApiKey;
        var cityUrl = Uri.EscapeDataString(city);
        var url = $"http://api.weatherapi.com/v1/current.json?key={apiKey}&q={cityUrl}&aqi=no";
        var weatherResponse = await httpClient.GetFromJsonAsync<WeatherResponse>(url);
        return weatherResponse!.Current.Condition.Text;
    }
}