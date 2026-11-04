using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using WebAPI_AI.DTOs;
using WebAPI_AI.Services.Chatbots;

namespace WebAPI_AI.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController(IChatClientFactory chatClientFactory, ChatOptions chatOptions)
    : ControllerBase
{
    [HttpPost("send")]
    public async Task<ActionResult<string>> Send([FromBody] SendMessageDTO dto)
    {
        var chatbot = await CreateChatBotAsync();
        var aiResponse = string.Empty;

        try
        {
            await chatbot.SendMessageStreamAsync(dto.Text, async delta =>
            {

            }, HttpContext.RequestAborted);
        }
        catch (OperationCanceledException)
        {

        }
        finally
        {
            aiResponse = chatbot.Conversation[^1].Text;
        }

        return aiResponse;
    }

    private async Task<Chatbot> CreateChatBotAsync()
    {
        return new Chatbot(chatClientFactory, chatOptions, []);
    }
}
