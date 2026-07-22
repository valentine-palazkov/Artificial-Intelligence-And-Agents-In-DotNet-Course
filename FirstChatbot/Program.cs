using System.ClientModel;
using System.Text;
using FirstChatbot;
using OpenAI;
using OpenAI.Chat;

var lmSettings = LmSettingsExtensions.Load();

var client = new ChatClient(lmSettings.Model, new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
{
    Endpoint = lmSettings.Endpoint
});

Console.WriteLine("Enter your prompt or press Enter to exit");
Console.WriteLine();

var chatHistory = new List<ChatMessage>();

const string systemPrompt = """
                            You are a helpful assistant.
                            You must answer in English.
                            Answers must be in plain text; do not use formatting such as Markdown.
                            """;

var systemPromptMessage = ChatMessage.CreateSystemMessage(systemPrompt);
chatHistory.Add(systemPromptMessage);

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
    chatHistory.Add(ChatMessage.CreateUserMessage(userPrompt));
    Console.WriteLine();

    var stream = client.CompleteChatStreamingAsync(chatHistory);
    
    Console.Write("AI: ");
    
    var answerStringBuilder = new StringBuilder();
    
    await foreach (StreamingChatCompletionUpdate update in stream)
    {
        foreach (var content in update.ContentUpdate)
        {
            Console.Write(content.Text);
            answerStringBuilder.Append(content.Text);
        }
        
    }
    
    chatHistory.Add(ChatMessage.CreateAssistantMessage(answerStringBuilder.ToString()));

    Console.WriteLine();
    Console.WriteLine();
}