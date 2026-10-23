using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

namespace WebAPI_AI.Services.Chatbots;

public class ChatClientFactory(LmSettings settings, IServiceProvider sp)
    : IChatClientFactory
{
    public IChatClient Create()
    {
        var client = new OpenAI.Chat.ChatClient(settings.Model, new ApiKeyCredential(settings.ApiKey), new OpenAIClientOptions
        {
            Endpoint = settings.Endpoint
        }).AsIChatClient();

        return client.AsBuilder().UseFunctionInvocation(null, c => { c.IncludeDetailedErrors = true; }).Build(sp);
    }
}