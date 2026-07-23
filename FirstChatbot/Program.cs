using System.ClientModel;
using FirstChatbot;
using FirstChatbot.Chatbots;
using Microsoft.Extensions.AI;
using OpenAI;

var lmSettings = LmSettingsExtensions.Load();

IChatClient client = new OpenAI.Chat.ChatClient(lmSettings.Model, new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
{
    Endpoint = lmSettings.Endpoint
}).AsIChatClient();

await GenericChatBot.Run(client);