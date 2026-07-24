using BlazorAI.DTOs;
using Microsoft.Extensions.AI;

namespace BlazorAI.Services.Chatbots;

public class RealChatbot : IChatbot
{
    private readonly IChatClient _chatClient;
    private readonly List<ChatMessage> _messages = [];
    public List<ChatMessageUI> Conversation { get; } = [];

    public RealChatbot(IChatClient chatClient)
    {
        _chatClient = chatClient;
        
        const string systemPrompt = """
                                    You are an assistant that answers general questions.
                                    You must answer in English.
                                    Responses should be concise unless instructed otherwise.
                                    Responses must be in plain text; do not use formats such as Markdown.
                                    If a tool fails, read the exception message to see if you can fix it by making any adjustments. Inform the user of any adjustments you make.
                                    """;
        
        _messages.Add(new ChatMessage(ChatRole.System, systemPrompt));
    }

    public bool IsProcessing { get; private set; }
    public event Action? OnChange;
    public void CancelCurrentResponse()
    {
        throw new NotImplementedException();
    }

    public async Task SendMessageAsync(string userText,
        CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(userText))
        {
            return;
        }
        
        if(IsProcessing)
        {
            return;
        }

        IsProcessing = true;

        try
        {
            Conversation.Add(new ChatMessageUI { Role = MessageRole.User, Text = userText });
            _messages.Add(new ChatMessage(ChatRole.User, userText));
        
            Conversation.Add(new ChatMessageUI { Role = MessageRole.AI, Text = string.Empty });

            NotifyChange();
        
            await SendMessagesToTheAssistantAsync(cancellationToken);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    private async Task SendMessagesToTheAssistantAsync(CancellationToken cancellationToken)
    {
        var updates = new List<ChatResponseUpdate>();
        
        await foreach(var update in _chatClient.GetStreamingResponseAsync(_messages, cancellationToken: cancellationToken))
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

    public async Task ResolveApprovalAsync(bool approved,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}