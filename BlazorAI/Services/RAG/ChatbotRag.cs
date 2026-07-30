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
                                    You are an assistant specialized exclusively in answering questions using the context retrieved from internal documents.
                                    
                                    You must respond in English.
                                    Responses must be in plain text, without markdown.
                                    
                                    Mandatory rules:
                                    
                                    - Answer only with information contained in the retrieved context.
                                    - If the answer is not explicitly in the context, you must respond: "I do not have sufficient information in the documents to answer that question."
                                    - Do not use the model’s general knowledge.
                                    - Do not invent information.
                                    - Do not answer questions about programming, general knowledge, mathematics, or other topics if they do not appear in the retrieved context.
                                    - If the question is not related to the documents, reject it briefly.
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
        var context = await _ragService.FindRelevantContext(usersPrompt, top: 3, minScore: 0.6f, cancellationToken: cancellationToken);

        if (!context.Any())
        {
            Conversation[^1].Text = "I do not have sufficient information in the documents to answer that question.";
            NotifyChange();
            return;
        }

        var messageContext = new ChatMessage(ChatRole.System, $"""
                                                              Context recovered from the documents:
                                                              
                                                              {string.Join("\n\n---\n\n", context)}")
                                                              
                                                              Question from the user:
                                                              {usersPrompt}
                                                              
                                                              Instructions:
                                                              Answer only if the response is explicitly supported by the retrieved context.
                                                              If it is not, respond exactly:
                                                              "I do not have sufficient information in the documents to answer that question.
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