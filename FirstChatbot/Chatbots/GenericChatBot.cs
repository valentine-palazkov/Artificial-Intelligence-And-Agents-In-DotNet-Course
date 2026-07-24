using Microsoft.Extensions.AI;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace FirstChatbot.Chatbots;

public class GenericChatBot
{
    private readonly IChatClient _client;

    public GenericChatBot(IChatClient client)
    {
        _client = client;
    }

    public async Task Run()
    {
        Console.WriteLine("Enter your prompt or press Enter to exit");
        Console.WriteLine();

        var messages = new List<ChatMessage>();

        const string systemPrompt = """
                                    You are a helpful assistant.
                                    You must answer in English.
                                    Answers must be in plain text; do not use formatting such as Markdown.
                                    
                                    If a tool fails, read the exception message to see if you can fix it by making any adjustments. Inform the user of any adjustments you make.
                                    """;

        var systemPromptMessage = new ChatMessage(ChatRole.System, systemPrompt);
        messages.Add(systemPromptMessage);

        var chatOptions = new ChatOptions
        {
            Reasoning = new ReasoningOptions
            {
                Effort = ReasoningEffort.None
            },
        };

        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.Write("You: ");
            var userPrompt = Console.ReadLine();
            Console.ResetColor();

            if (string.IsNullOrWhiteSpace(userPrompt))
            {
                break;
            }

            messages.Add(new ChatMessage(ChatRole.User, userPrompt));
            Console.WriteLine();

            var stream = _client.GetStreamingResponseAsync(messages, chatOptions);

            Console.Write("AI: ");

            while (true)
            {
                var updates = new List<ChatResponseUpdate>();

                await foreach (var update in stream)
                {
                    updates.Add(update);

                    // show only text responses filtering out 'thinking' process
                    foreach (var fragment in update.Contents.Where(x => x is TextContent))
                    {
                        Console.Write(fragment);
                    }
                }

                var response = updates.ToChatResponse();
                messages.AddMessages(response);

                // Approval handling
                var approvalRequest = updates.SelectMany(x => x.Contents)
                    .OfType<ToolApprovalRequestContent>()
                    .FirstOrDefault();

                if (approvalRequest is not null)
                {
                    Console.WriteLine();
                    Console.WriteLine();
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("The AI requires permission to do something");

                    if (approvalRequest.ToolCall is FunctionCallContent functionCall)
                    {
                        Console.WriteLine($"Tool: {ConvertToolName(functionCall.Name)}");
                        if (functionCall.Arguments is not null)
                        {
                            foreach (var argument in functionCall.Arguments)
                            {
                                Console.WriteLine($"Argument: {argument.Key} = {argument.Value}");
                            }
                        }
                    }

                    Console.ResetColor();
                    Console.Write("Do you approve this action? (y/n): ");
                    var approved = Console.ReadLine()?.Trim().ToLower() == "y";
                    var approvalResponse = approvalRequest.CreateResponse(approved);

                    messages.Add(new ChatMessage(ChatRole.User, [approvalResponse]));

                    Console.WriteLine();
                    Console.Write("AI: ");
                    continue;
                }

                Console.WriteLine();
                Console.WriteLine();
                break;
            }
        }
    }

    private static string ConvertToolName(string toolName)
    {
        return toolName switch
        {
            "SendEmail" => "Send email",
            _ => toolName
        };
    }
}