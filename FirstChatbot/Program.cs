using System.ClientModel;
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

    var response = await client.CompleteChatAsync(chatHistory);

    string aiReply = response.Value.Content[0].Text;
    chatHistory.Add(ChatMessage.CreateAssistantMessage(aiReply));

    Console.WriteLine($"AI: {aiReply}");
    Console.WriteLine();
}