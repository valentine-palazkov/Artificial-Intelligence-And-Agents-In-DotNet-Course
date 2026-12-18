using Microsoft.Extensions.AI;
using WebAPI_AI.DTOs;

namespace WebAPI_AI.Services.Chatbots;

public class Chatbot
{
    private readonly IChatClientFactory _chatClientFactory;
    private readonly ChatOptions _chatOptions;
    private readonly List<ChatMessage> _messages = [];
    public List<ChatMessageUI> Conversation { get; } = [];
    public List<ToolApprovalRequestContent> GeneratedApprovalRequests { get; } = [];
    public Chatbot(IChatClientFactory chatClientFactory, ChatOptions chatOptions, IEnumerable<ChatMessageUI>? history = null)
    {
        _chatClientFactory = chatClientFactory;
        _chatOptions = chatOptions;

        const string systemPrompt = """
                                    You are an assistant that answers general questions.
                                    You must answer in English.
                                    Responses should be concise unless instructed otherwise.
                                    If a tool fails, read the exception message to see if you can fix it by making any adjustments. Inform the user of any adjustments you make.
                                    """;

        _messages.Add(new ChatMessage(ChatRole.System, systemPrompt));

        if (history == null)
        {
            return;
        }

        Conversation.AddRange(history);
        _messages.AddRange(history.Select(m => new ChatMessage(m.Role == MessageRole.AI ? ChatRole.Assistant : ChatRole.User, m.Text)));
    }

    /// <summary>
    /// Sends a user prompt to the assistant and streams the response, updating the conversation as messages arrive.
    /// </summary>
    /// <remarks>Does nothing if the prompt is null, empty, or whitespace. If the operation is canceled, the
    /// cancellation is handled and the exception is rethrown.</remarks>
    /// <param name="userPrompt">The text of the user's message to send to the assistant.</param>
    /// <param name="onChange">An optional callback invoked as the assistant's response is received.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the assistant's response has been fully received.</returns>
    public async Task SendMessageStreamAsync(string userPrompt, Func<string, Task>? onChange, CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(userPrompt))
        {
            return;
        }

        try
        {
            Conversation.Add(new ChatMessageUI { Role = MessageRole.User, Text = userPrompt });
            _messages.Add(new ChatMessage(ChatRole.User, userPrompt));

            Conversation.Add(new ChatMessageUI { Role = MessageRole.AI, Text = string.Empty });
            await SendMessagesToTheAssistantAsync(cancellationToken, onChange);
        }
        catch (OperationCanceledException)
        {            
            HandleOperationCanceled();
            throw;
        }
    }

    private void HandleOperationCanceled()
    {
        if (Conversation.Count == 0 || Conversation[^1].Role != MessageRole.AI)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(Conversation[^1].Text))
        {
            Conversation[^1].Text += " [canceled]";
        }
        else
        {
            Conversation[^1].Text = "[Canceled response]";
        }
    }

    private async Task SendMessagesToTheAssistantAsync(CancellationToken cancellationToken, Func<string, Task>? onDelta = null)
    {
        var updates = new List<ChatResponseUpdate>();
        var client = _chatClientFactory.Create();
        await foreach(var update in client.GetStreamingResponseAsync(_messages, _chatOptions, cancellationToken: cancellationToken))
        {
            updates.Add(update);
            foreach (var textContent in update.Contents.OfType<TextContent>())
            {
                Conversation[^1].Text += textContent.Text;
                if (onDelta is null)
                {
                    continue;
                }

                await onDelta(Conversation[^1].Text);
            }
        }

        var response = updates.ToChatResponse();
        _messages.AddMessages(response);

        var approvalRequests = response.Messages
            .SelectMany(x => x.Contents)
            .OfType<ToolApprovalRequestContent>()
            .ToList();

        GeneratedApprovalRequests.AddRange(approvalRequests);

        if(string.IsNullOrWhiteSpace(Conversation[^1].Text))
        {
            Conversation.RemoveAt(Conversation.Count - 1);
        }
    }
}
