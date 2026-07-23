using System.Text;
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

        var chatHistory = new List<ChatMessage>();

        const string systemPrompt = """
                                    You are a helpful assistant.
                                    You must answer in English.
                                    Answers must be in plain text; do not use formatting such as Markdown.
                                    """;

        var systemPromptMessage = new ChatMessage(ChatRole.System, systemPrompt);
        chatHistory.Add(systemPromptMessage);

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
            chatHistory.Add(new ChatMessage(ChatRole.User, userPrompt));
            Console.WriteLine();

            var stream = _client.GetStreamingResponseAsync(chatHistory, chatOptions);
    
            Console.Write("AI: ");
    
            var answerStringBuilder = new StringBuilder();
    
            await foreach (var update in stream)
            {
                // store only text responses filtering out 'thinking' process
                foreach (var content in update.Contents.Where(x => x is TextContent))
                {
                    Console.Write(content);
                    answerStringBuilder.Append(content);
                }
        
            }
    
            chatHistory.Add(new ChatMessage(ChatRole.Assistant, answerStringBuilder.ToString()));

            Console.WriteLine();
            Console.WriteLine();
        }
    }
}