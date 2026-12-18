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

/// <summary>
/// Provides weather information by querying the WeatherAPI service.
/// </summary>
/// <param name="httpClient">The client used to send HTTP requests to the weather API.</param>
/// <param name="lmSettings">The monitor that provides access to the current language model settings, including the weather API key.</param>
internal class WeatherApiService(HttpClient httpClient, IOptionsMonitor<LmSettings> lmSettings) : IWeatherService
{
    /// <summary>
    /// Gets the current weather for the specified city by querying the WeatherAPI service.
    /// </summary>
    /// <param name="city">The city for which to retrieve weather information.</param>
    /// <returns>The current weather condition for the specified city.</returns>
    public async Task<string> GetWeather(string city)
    {
        var apiKey = lmSettings.CurrentValue.WeatherApiKey;
        var cityUrl = Uri.EscapeDataString(city);
        var url = $"http://api.weatherapi.com/v1/current.json?key={apiKey}&q={cityUrl}&aqi=no";
        var weatherResponse = await httpClient.GetFromJsonAsync<WeatherResponse>(url);
        return weatherResponse!.Current.Condition.Text;
    }
}