using Microsoft.Extensions.AI;
using WebAPI_AI.Services.Chatbots;

namespace WebAPI_AI.Utilities;

/// <summary>
/// Provides extension methods for resolving AI tools from a service provider.
/// </summary>
/// <remarks>Includes weather, email, and approval-required email tools that can be supplied to an AI
/// agent.</remarks>
public static class Tools
{
    public static IEnumerable<AITool> GetTools(this IServiceProvider sp)
    {
        var weatherService = sp.GetRequiredService<IWeatherService>();
        yield return AIFunctionFactory.Create(weatherService.GetWeather,
            new AIFunctionFactoryOptions
            {
                Name = "get_weather",
                Description = "Get the current weather for the given city.",
            });

        var evaluateWeatherConditions = sp.GetRequiredService<EvaluateWeatherConditions>();
        yield return AIFunctionFactory.Create(evaluateWeatherConditions.EvaluateConditions,
            new AIFunctionFactoryOptions
            {
                Name = "evaluate_weather_conditions",
                // it's a key to specify a good description thus AI will decide to invoke it. 
                Description = "Evaluate the current weather conditions (for example: 'sunny', 'cloudy', 'rainy', 'snowy' etc) and determine whether it's a good time to engage in outdoor activities.",
            });

        var getEmailService = sp.GetRequiredService<FakeGetEmailService>();

        yield return AIFunctionFactory.Create(getEmailService.GetEmail);

        // Approval-required function
        var sendEmailService = sp.GetRequiredService<FakeSendEmailService>();
        var sendEmailTool = AIFunctionFactory.Create(sendEmailService.SendEmail);
        yield return new ApprovalRequiredAIFunction(sendEmailTool);
    }
}