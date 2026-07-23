namespace FirstChatbot.Services;

public class EvaluateWeatherConditions
{
    public string EvaluateConditions(string weatherConditions)
    {
        weatherConditions = weatherConditions.ToLowerInvariant();
        if(weatherConditions.Contains("rain", StringComparison.OrdinalIgnoreCase))
        {
            return "It looks like it's raining. Don't forget your umbrella!";
        }
        else if(weatherConditions.Contains("sunny", StringComparison.OrdinalIgnoreCase))
        {
            return "It's sunny outside. A great day for outdoor activities!";
        }
        else if(weatherConditions.Contains("cloudy", StringComparison.OrdinalIgnoreCase))
        {
            return "It's cloudy today. You might want to keep an eye on the weather";
        }
        else if(weatherConditions.Contains("snow", StringComparison.OrdinalIgnoreCase))
        {
            return "Snow is falling! Stay warm and drive safely";
        }
        else
        {
            return "Normal conditions";
        }
    }
}