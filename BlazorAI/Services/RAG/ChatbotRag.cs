using BlazorAI.DTOs;
using Microsoft.Extensions.AI;

namespace BlazorAI.Services.RAG;

public class ChatbotRag : IChatbot
{
    public List<ChatMessageUI> Conversation { get; } = [];
    private CancellationTokenSource? _cts;
    private readonly IChatClient _chatClient;
    private readonly ChatOptions _chatOptions;
    private readonly IRagService _ragService;
    private readonly List<ChatMessage> _messages = [];

    public ChatbotRag(IChatClient chatClient,
        ChatOptions chatOptions,
        IRagService ragService)
    {
        _chatClient = chatClient;
        _chatOptions = chatOptions;
        _ragService = ragService;

        const string systemPrompt = """
                                    You are an assistant that answers questions about a company's internal documents.
                                    You must answer in English.
                                    Answers should be concise unless instructed otehrwise.
                                    Responses must be in plain text; do not use formats such as Markdown.
                                    
                                    Prioritize using the context retrieved from documents.
                                    If the answer is not in the context, state it clearly.
                                    Do not invent policies, processes, or data that are not present in the context.
                                    """;

        _messages.Add(new ChatMessage(ChatRole.System, systemPrompt));
    }

    public bool IsProcessing { get; private set; }
    public ApprovalRequestUi? PendingApproval { get; private set; }
    public event Action? OnChange;

    public void CancelCurrentResponse()
    {
        if (IsProcessing && _cts is not null)
        {
            _cts.Cancel();
        }
    }

    public async Task SendMessageAsync(string userText,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userText))
        {
            return;
        }

        if (IsProcessing || PendingApproval is not null)
        {
            return;
        }

        IsProcessing = true;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        try
        {
            Conversation.Add(new ChatMessageUI { Role = MessageRole.User, Text = userText });
            _messages.Add(new ChatMessage(ChatRole.User, userText));

            Conversation.Add(new ChatMessageUI { Role = MessageRole.AI, Text = string.Empty });

            NotifyChange();

            await SendMessagesToTheAssistantAsync(userText, _cts.Token);
        }
        catch (OperationCanceledException)
        {
            HandleOperationCanceled();
        }
        finally
        {
            HandleFinally();
        }
    }

    private async Task SendMessagesToTheAssistantAsync(string usersPrompt, CancellationToken cancellationToken)
    {
        var context = await _ragService.FindRelevantContext(usersPrompt, top: 3, cancellationToken: cancellationToken);

        var messageContext = new ChatMessage(ChatRole.System, $"""
                                                              Context recovered from the documents:
                                                              
                                                              {string.Join("\n\n---\n\n", context)}")
                                                              
                                                              """);

        var messagesToSend = new List<ChatMessage>();
        messagesToSend.AddRange(_messages);
        messagesToSend.Insert(_messages.Count - 1, messageContext);
        
        var updates = new List<ChatResponseUpdate>();

        await foreach (var update in _chatClient.GetStreamingResponseAsync(messagesToSend, _chatOptions,
                           cancellationToken: cancellationToken))
        {
            updates.Add(update);
            foreach (var textContent in update.Contents.OfType<TextContent>())
            {
                Conversation[^1].Text += textContent.Text;
                NotifyChange();
            }
        }

        var response = updates.ToChatResponse();
        _messages.AddMessages(response);
    }


    private void NotifyChange()
    {
        OnChange?.Invoke();
    }

    public Task ResolveApprovalAsync(bool approved,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    private void HandleOperationCanceled()
    {
        if (!Conversation.Any() || Conversation[^1].Role != MessageRole.AI)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Conversation[^1].Text))
        {
            Conversation[^1].Text = "[Canceled response]";
        }
        else
        {
            Conversation[^1].Text += " [canceled]";
        }
    }

    private void HandleFinally()
    {
        IsProcessing = false;
        _cts?.Dispose();
        _cts = null;
        NotifyChange();
    }
}