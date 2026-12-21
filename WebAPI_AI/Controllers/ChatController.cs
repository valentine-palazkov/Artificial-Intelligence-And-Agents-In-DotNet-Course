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
using OpenAI.Chat;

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

        var approvalRequest = await GetPendingApprovalRequest(id, userId);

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
                .ToList(),
            PendingApproval = approvalRequest?.ToDto()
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

    [HttpPost("ResolveApproval")]
    public async Task<IActionResult> ResolveApproval([FromBody] ResolveApprovalDTO dto)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var conversationDB = await dbContext.ChatConversations
            .Include(x => x.Messages.OrderBy(x => x.Order))
            .FirstOrDefaultAsync(c => c.Id == dto.ConversationId && c.UserId == userId);

        if (conversationDB == null)
        {
            return BadRequest("The conversation does not exist.");
        }

        var approvalRequest = await GetPendingApprovalRequest(dto.ConversationId, userId);
        if (approvalRequest == null)
        {
            return BadRequest("The conversation does not have an active pending approval.");
        }

        approvalRequest.Status = dto.Approved
            ? ChatApprovalRequestStatus.Approved
            : ChatApprovalRequestStatus.Rejected;
        approvalRequest.ResolvedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        var chatMessagesUI = conversationDB.Messages.Select(m => new ChatMessageUI
        {
            Role = m.Role,
            Text = m.Text
        }).ToList();

        chatMessagesUI.Add(new ChatMessageUI
        {
            Role = MessageRole.System,
            Text = dto.Approved ? "Action approved by user" : "Action rejected by user"
        });

        await SaveMessages(dto.ConversationId, userId, chatMessagesUI.ToArray());

        var nextApprovalRequest = await GetPendingApprovalRequest(dto.ConversationId, userId);

        if (nextApprovalRequest is not null)
        {
            return Ok();
        }

        var resolvedBatch = await dbContext.ApprovalRequests
            .Where(r => r.ChatConversationId == dto.ConversationId
                && r.Conversation.UserId == userId
                && (r.Status == ChatApprovalRequestStatus.Approved
                || r.Status == ChatApprovalRequestStatus.Rejected))
            .OrderBy(r => r.Order)
            .ToListAsync();

        var requests = resolvedBatch
            .Select(x => JsonSerializer.Deserialize<ToolApprovalRequestContent>(x.RequestJson, AIJsonUtilities.DefaultOptions))
            .ToList();

        var responses = new List<ToolApprovalResponseContent>();

        for(int i = 0; i < requests.Count; i++)
        {
            var currentRequest = requests[i];
            var currentResolvedBatchItem = resolvedBatch[i];

            bool approved = currentResolvedBatchItem.Status == ChatApprovalRequestStatus.Approved;

            var response = currentRequest!.CreateResponse(approved);

            responses.Add(response);
        }

        var chatbot = await CreateChatBotAsync(dto.ConversationId, userId);
        await chatbot.RespondToApprovalRequests(requests!, responses, HttpContext.RequestAborted);

        foreach(var item in resolvedBatch)
        {
            item.Status = ChatApprovalRequestStatus.Completed;
        }

        await SaveMessages(dto.ConversationId, userId, chatbot.Conversation.ToArray());
        await PersistApprovalRequests(dto.ConversationId, chatbot.GeneratedApprovalRequests);

        return Ok();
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

        // Validate that the conversation exists and belongs to the signed-in user
        if (dto.ConversationId is null)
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

        // Set the response content type to NDJSON and disable caching for streaming
        Response.ContentType = "application/x-ndjson";
        Response.Headers.CacheControl = "no-cache";

        // Notify the client that the conversation has started
        await WriteStreamEvent(StreamEvent.StartConversation, new { id = conversationId });

        // Create a new chatbot instance for the conversation and user, which will load the conversation history from the database.
        var chatbot = await CreateChatBotAsync(conversationId, userId);

        // Send the user's message to the chatbot and stream the assistant's response back to the client, saving the conversation messages to the database when complete or canceled.
        try
        {
            await chatbot.SendMessageStreamAsync(dto.Text, async delta =>
            {
                // Stream each fragment of the assistant's response back to the client as it arrives.
                await WriteStreamEvent(StreamEvent.Delta, new { text = delta });
            }, HttpContext.RequestAborted);

            // When the assistant's response is complete, save the conversation messages and any generated approval requests to the database.
            await SaveMessages(conversationId, userId, chatbot.Conversation.ToArray());

            // If the assistant generated any approval requests, persist them to the database and notify the client that approval is required.
            if (chatbot.GeneratedApprovalRequests.Count > 0)
            {
                await PersistApprovalRequests(conversationId, chatbot.GeneratedApprovalRequests);

                var pendingApproval = await GetPendingApprovalRequest(conversationId, userId);
                var pendingApprovalDto = pendingApproval?.ToDto();

                await WriteStreamEvent(StreamEvent.ApprovalRequired, new
                {
                    toolName = pendingApprovalDto?.ToolName,
                    arguments = pendingApprovalDto?.Arguments
                });
            }
        }
        catch (OperationCanceledException)
        {
            // If the operation was canceled, save the messages received so far and rethrow the exception to propagate the cancellation.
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
    /// Retrieves the earliest pending approval request for a conversation.
    /// </summary>
    /// <param name="conversationId">The identifier of the chat conversation.</param>
    /// <param name="userId">The identifier of the user who owns the conversation.</param>
    /// <returns>The pending approval request with the lowest order for the conversation and user, or <see langword="null"/> if
    /// none exists.</returns>
    private async Task<ChatApprovalRequest?> GetPendingApprovalRequest(Guid conversationId, string userId)
    {
        return await dbContext.ApprovalRequests
            .Where(r => r.ChatConversationId == conversationId
                    && r.Conversation.UserId == userId
                    && r.Status == ChatApprovalRequestStatus.Pending)
            .OrderBy(r => r.Order)
            .FirstOrDefaultAsync();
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

    private async Task PersistApprovalRequests(Guid conversationId, List<ToolApprovalRequestContent> approvalRequests)
    {
        if(approvalRequests.Count == 0)
        {
            return;
        }

        var order = -1;

        var approvalRequestsExist = await dbContext.ApprovalRequests
            .AnyAsync(r => r.ChatConversationId == conversationId);

        // If approval requests already exist for this conversation, retrieve the maximum order value to continue the sequence.
        if (approvalRequestsExist)
        {
            order = await dbContext.ApprovalRequests
                .Where(r => r.ChatConversationId == conversationId)
                .Select(r => r.Order)
                .MaxAsync();
        }

        // Persist the approval requests to the database with the appropriate order and status.
        var now = DateTime.UtcNow;
        foreach (var approvalRequest in approvalRequests)
        {
            order++;
            if(approvalRequest.ToolCall is not FunctionCallContent functionCall)
            {
                continue;
            }

            dbContext.ApprovalRequests.Add(new ChatApprovalRequest
            {
                ChatConversationId = conversationId,
                Order = order,
                Status = ChatApprovalRequestStatus.Pending,
                ToolName = Chatbot.ConvertFunctionName(functionCall.Name),
                ArgumentsJson = JsonSerializer.Serialize(functionCall.Arguments, AIJsonUtilities.DefaultOptions),
                RequestJson = JsonSerializer.Serialize(approvalRequest, AIJsonUtilities.DefaultOptions),
                CreatedAtUtc = now
            });
        }

        await dbContext.SaveChangesAsync();
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
