using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using System.Security.Claims;
using WebAPI_AI.Data;
using WebAPI_AI.DTOs;
using WebAPI_AI.Entities;
using WebAPI_AI.Services.Chatbots;
using Microsoft.EntityFrameworkCore;
using WebAPI_AI.Utilities;
using System.Text.Json;

namespace WebAPI_AI.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController(IChatClientFactory chatClientFactory, ChatOptions chatOptions, ApplicationDbContext dbContext)
    : ControllerBase
{
    /// <summary>
    /// Retrieves a list of conversation summaries for the authenticated user, ordered by most recently updated.
    /// </summary>
    /// <returns>An action result containing the list of conversation summaries, or an unauthorized result if the user cannot be
    /// identified.</returns>
    [HttpGet("GetConversations")]
    public async Task<ActionResult<List<ConversationSummaryDTO>>> GetConversations()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        var conversations = await dbContext
            .ChatConversations
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Select(c => new ConversationSummaryDTO
            {
                Id = c.Id,
                Title = c.Title
            })
            .ToListAsync();
        return conversations;
    }

    /// <summary>
    /// Retrieves a chat conversation with its messages for the authenticated user.
    /// </summary>
    /// <param name="id">The unique identifier of the conversation to retrieve.</param>
    /// <returns>An action result containing the conversation data transfer object with its messages ordered by sequence; a
    /// forbidden result if the user is not authenticated, or a not-found result if the conversation does not exist or
    /// does not belong to the user.</returns>
    [HttpGet("GetConversation")]
    public async Task<ActionResult<ConversationDTO>> GetConversation(Guid id)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Forbid();
        }

        var conversationDb = await dbContext
            .ChatConversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (conversationDb == null)
        {
            return NotFound();
        }

        var conversationDto = new ConversationDTO
        {
            Id = conversationDb.Id,
            Messages = conversationDb.Messages
                .OrderBy(m => m.Order)
                .Select(m => new ChatMessageUI
                {
                    Role = m.Role,
                    Text = m.Text
                })
                .ToList()
        };
        return conversationDto;
    }

    /// <summary>
    /// Creates a new chat conversation for the authenticated user.
    /// </summary>
    /// <returns>An action result containing the identifier of the newly created conversation, or an unauthorized result if the
    /// user is not authenticated.</returns>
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

    /// <summary>
    /// Sends a message to the AI chatbot for the specified conversation and returns the AI's response.
    /// </summary>
    /// <remarks>The conversation must belong to the signed-in user. The request is canceled when the client
    /// disconnects, in which case the last received response fragment is still returned.</remarks>
    /// <param name="dto">The message to send, including the target conversation identifier and the message text.</param>
    /// <returns>An action result containing the AI's response text, or a message describing the validation failure when the user
    /// is not signed in, the conversation identifier is missing, or the conversation does not exist.</returns>
    [HttpPost("send")]
    public async Task Send([FromBody] SendMessageDTO dto)
    {
        var userId = GetUserId();
        if(userId == null)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            await WriteStreamEvent(StreamEvent.Error, new { Message = "You must sign in." });
            return;
        }

        if(dto.ConversationId is null)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            await WriteStreamEvent(StreamEvent.Error, new { Message = "You must provide the conversation Id." });
            return;
        }

        var conversationId = dto.ConversationId.Value;

        var conversationExists = await dbContext
            .ChatConversations
            .AnyAsync(c => c.Id == conversationId && c.UserId == userId);

        if (!conversationExists)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            await WriteStreamEvent(StreamEvent.Error, new { Message = "The conversation does not exist." });
            return;
        }

        Response.ContentType = "application/x-ndjson";
        Response.Headers.CacheControl = "no-cache";

        await WriteStreamEvent(StreamEvent.StartConversation, new { id = conversationId });

        var chatbot = await CreateChatBotAsync(conversationId, userId);

        try
        {
            await chatbot.SendMessageStreamAsync(dto.Text, async delta =>
            {
                await WriteStreamEvent(StreamEvent.Delta, new { text = delta });
            }, HttpContext.RequestAborted);

            await SaveMessages(conversationId, userId, chatbot.Conversation.ToArray());
        }
        catch (OperationCanceledException)
        {
            await SaveMessages(conversationId, userId, chatbot.Conversation.ToArray());
        }
    }

    [HttpPost("DeleteConversation")]
    public async Task<IActionResult> DeleteConversation([FromBody] Guid conversationId)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var deletedConversation = await dbContext.ChatConversations.Where(c => c.Id == conversationId && c.UserId == userId)
            .ExecuteDeleteAsync();

        if(deletedConversation == 0)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Persists the specified chat messages to the database for the given conversation.
    /// </summary>
    /// <remarks>Does nothing if the conversation is not found for the specified user.</remarks>
    /// <param name="conversationId">The unique identifier of the conversation to which the messages belong.</param>
    /// <param name="userId">The unique identifier of the user who owns the conversation.</param>
    /// <param name="messages">The messages to persist, stored in the order they appear in the array.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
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

        // The chatbot's conversation contains the full history plus the new exchange,
        // so only persist the messages that are not already stored.
        bool firstMessageArrived = conversation.Messages.Count == 0;
        var nextOrder = firstMessageArrived
            ? 0
            : conversation.Messages.Max(m => m.Order) + 1;

        for(int i = conversation.Messages.Count; i < messages.Length; i++)
        {
            var message = messages[i];
            dbContext.Messages.Add(new Entities.ChatMessage
            {
                ChatConversationId = conversationId,
                Role = message.Role,
                Text = message.Text,
                Order = nextOrder + (i - conversation.Messages.Count)
            });
        }

        conversation.Title = GetConversationTitle(conversation.Title, messages);

        conversation.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Derives a conversation title from the current title or the first user message.
    /// </summary>
    /// <param name="currentTitle">The current conversation title.</param>
    /// <param name="messages">The messages in the conversation.</param>
    /// <returns>The current title if it is not the default "New chat" title or if the first user message is empty; otherwise the
    /// trimmed first user message, truncated to 60 characters with a trailing ".." when longer.</returns>
    private static string GetConversationTitle(string currentTitle, ChatMessageUI[] messages)
    {
        if(currentTitle != "New chat")
        {
            return currentTitle;
        }

        var firstUserMessage = messages.FirstOrDefault(m => m.Role == MessageRole.User)?
            .Text.Trim();
        
        if(string.IsNullOrWhiteSpace(firstUserMessage))
        {
            return currentTitle;
        }

        return firstUserMessage.Length <= 60
            ? firstUserMessage
            : firstUserMessage[..60] + "..";
    }

    /// <summary>
    /// Creates a new instance of the Chatbot class for the specified conversation and user.
    /// </summary>
    /// <param name="conversationId"></param>
    /// <param name="userId"></param>
    /// <returns></returns>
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

    private async Task WriteStreamEvent(StreamEvent type, object data)
    {
        var theEvent = JsonSerializer.Serialize(new { type = type.ToString(), data });

        await Response.WriteAsync(theEvent + "\n");
        await Response.Body.FlushAsync();
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
