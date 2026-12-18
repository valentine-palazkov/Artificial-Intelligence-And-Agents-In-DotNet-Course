using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using System.Security.Claims;
using WebAPI_AI.Data;
using WebAPI_AI.DTOs;
using WebAPI_AI.Entities;
using WebAPI_AI.Services.Chatbots;
using Microsoft.EntityFrameworkCore;

namespace WebAPI_AI.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController(IChatClientFactory chatClientFactory, ChatOptions chatOptions, ApplicationDbContext dbContext)
    : ControllerBase
{
    [HttpPost("NewChat")]
    public async Task<IActionResult> NewChat()
    {
        var userId = GetUserId();
        if(userId == null)
        {
            return Unauthorized();
        }

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var conversation = new ChatConversation
        {
            Id = id,
            Title = "New chat",
            UserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.ChatConversations.Add(conversation);
        await dbContext.SaveChangesAsync();

        return Ok(new {id});
    }

    [HttpPost("send")]
    public async Task<ActionResult<string>> Send([FromBody] SendMessageDTO dto)
    {
        var userId = GetUserId();
        if(userId == null)
        {
            return "You must sign in.";
        }

        if(dto.ConversationId is null)
        {
            return "You must send the conversation Id.";
        }

        var conversationId = dto.ConversationId.Value;

        var conversationExists = await dbContext
            .ChatConversations
            .AnyAsync(c => c.Id == conversationId && c.UserId == userId);

        if (!conversationExists)
        {
            return "The conversation does not exist.";
        }

        var chatbot = await CreateChatBotAsync(conversationId, userId);
        var aiResponse = string.Empty;

        try
        {
            await chatbot.SendMessageStreamAsync(dto.Text, async delta =>
            {

            }, HttpContext.RequestAborted);

            await SaveMessages(conversationId, userId, chatbot.Conversation.ToArray());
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

    private async Task SaveMessages(Guid conversationId, string userId, ChatMessageUI[] messages)
    {
        var conversation = await dbContext
            .ChatConversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId);

        if(conversation == null)
        {
            return;
        }

        var persistedMessages = conversation.Messages.OrderBy(m => m.Order).ToList();
        for(int i = 0; i < messages.Length; i++)
        {
            var message = messages[i];
            dbContext.Messages.Add(new Entities.ChatMessage
            {
                ChatConversationId = conversationId,
                Role = message.Role,
                Text = message.Text,
                Order = i
            });
        }

        conversation.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
    }

    private async Task<Chatbot> CreateChatBotAsync(Guid conversationId, string userId)
    {
        var messages = await dbContext
            .Messages
            .Where(m => m.ChatConversationId == conversationId && m.ChatConversation.UserId == userId)
            .OrderBy(m => m.Order)
            .ToArrayAsync();

        var chatMessagesUI = messages.Select(m => new ChatMessageUI
        {
            Role = m.Role,
            Text = m.Text
        }).ToArray();

        return new Chatbot(chatClientFactory, chatOptions, chatMessagesUI);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
