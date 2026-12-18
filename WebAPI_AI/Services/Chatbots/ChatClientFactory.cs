using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace WebAPI_AI.Services.Chatbots;

public class ChatClientFactory(IOptions<LmSettings> settingsOptions, IServiceProvider sp)
    : IChatClientFactory
{
    /// <summary>
    /// Creates a new instance of the IChatClient interface using the configured settings and service provider.
    /// </summary>
    /// <returns></returns>
    public IChatClient Create()
    {
        var settings = settingsOptions.Value;
        var client = new OpenAI.Chat.ChatClient(settings.Model, new ApiKeyCredential(settings.ApiKey), new OpenAIClientOptions
        {
            Endpoint = settings.Endpoint
        }).AsIChatClient();

        return client.AsBuilder().UseFunctionInvocation(null, c => { c.IncludeDetailedErrors = true; }).Build(sp);
    }
}