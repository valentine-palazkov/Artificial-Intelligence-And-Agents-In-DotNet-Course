using BlazorAI.DTOs;
using Microsoft.Extensions.AI;

namespace BlazorAI.Services.Chatbots;

public class RealChatbot : IChatbot
{
    private readonly IChatClient _chatClient;
    private readonly ChatOptions _chatOptions;
    private readonly List<ChatMessage> _messages = [];
    public List<ChatMessageUI> Conversation { get; } = [];
    private readonly Queue<ToolApprovalRequestContent> _pendingApprovals = new();
    private CancellationTokenSource? _cts;

    public RealChatbot(IChatClient chatClient, ChatOptions chatOptions)
    {
        _chatClient = chatClient;
        _chatOptions = chatOptions;

        // const string systemPrompt = """
        //                             You are an assistant that answers general questions.
        //                             You must answer in English.
        //                             Responses should be concise unless instructed otherwise.
        //                             Responses must be in plain text; do not use formats such as Markdown.
        //                             If a tool fails, read the exception message to see if you can fix it by making any adjustments. Inform the user of any adjustments you make.
        //                             """;
        
        const string systemPrompt = """
                                    You are an assistant that answers general questions.
                                    You must answer in English.
                                    Responses should be concise unless instructed otherwise.
                                    If a tool fails, read the exception message to see if you can fix it by making any adjustments. Inform the user of any adjustments you make.
                                    """;
        
        _messages.Add(new ChatMessage(ChatRole.System, systemPrompt));
    }

    public bool IsProcessing { get; private set; }
    public ApprovalRequestUi? PendingApproval { get; private set; }
    public event Action? OnChange;
    public void CancelCurrentResponse()
    {
        if(IsProcessing && _cts is not null)
        {
            _cts.Cancel();
        }
    }

    public async Task SendMessageAsync(string userText,
        CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(userText))
        {
            return;
        }
        
        if(IsProcessing || PendingApproval is not null)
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
        
            await SendMessagesToTheAssistantAsync(_cts.Token);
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

    private async Task SendMessagesToTheAssistantAsync(CancellationToken cancellationToken)
    {
        var updates = new List<ChatResponseUpdate>();
        
        await foreach(var update in _chatClient.GetStreamingResponseAsync(_messages, _chatOptions, cancellationToken: cancellationToken))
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
        
        var approvalRequests = response.Messages
            .SelectMany(x => x.Contents)
            .OfType<ToolApprovalRequestContent>()
            .ToList();

        if (approvalRequests.Count == 0)
        {
            return;
        }

        foreach (var approvalRequest in approvalRequests)
        {
            _pendingApprovals.Enqueue(approvalRequest);
        }

        // remove the empty bubble from the AI
        if (string.IsNullOrWhiteSpace(Conversation[^1].Text))
        {
            Conversation.RemoveAt(Conversation.Count - 1);
        }

        DisplayNextApprovalRequest();
        NotifyChange();
    }
    
    private static string ConvertToolName(string toolName)
    {
        return toolName switch
        {
            "SendEmail" => "Send email",
            _ => toolName
        };
    }


    private void NotifyChange()
    {
        OnChange?.Invoke();
    }

    public async Task ResolveApprovalAsync(bool approved,
        CancellationToken cancellationToken = default)
    {
        if (PendingApproval is null || IsProcessing)
        {
            return;
        }

        IsProcessing = true;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            var approvalResponse = PendingApproval.ApprovalRequest.CreateResponse(approved);
            _messages.Add(new ChatMessage(ChatRole.User, [approvalResponse]));

            PendingApproval = null;

            Conversation.Add(new ChatMessageUI
            {
                Role = MessageRole.System,
                Text = approved ? "Action approved by the user" : "Action rejected by the user"
            });

            DisplayNextApprovalRequest();

            if (PendingApproval is not null)
            {
                NotifyChange();
                return;
            }

            NotifyChange();

            await SendMessagesToTheAssistantAsync(_cts.Token);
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

    private void HandleOperationCanceled()
    {
        if (!Conversation.Any() || Conversation[^1].Role != MessageRole.AI)
        {
            return;
        }

        if(string.IsNullOrWhiteSpace(Conversation[^1].Text))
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

    private void DisplayNextApprovalRequest()
    {
        if (_pendingApprovals.Count == 0)
        {
            PendingApproval = null;
            return;
        }

        var approvalRequest = _pendingApprovals.Dequeue();
        
        if (approvalRequest.ToolCall is FunctionCallContent functionCall)
        {
            PendingApproval = new ApprovalRequestUi
            {
                ApprovalRequest = approvalRequest,
                ToolName = ConvertToolName(functionCall.Name),
                Arguments = functionCall.Arguments?.ToDictionary(x => x.Key, x => x.Value) ?? []
            };
        }

    }
}