using FirstChatbot;
using FirstChatbot.Chatbots;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.ConfigureServices();
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.None);

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<GenericChatBot>();
await chatClient.Run();