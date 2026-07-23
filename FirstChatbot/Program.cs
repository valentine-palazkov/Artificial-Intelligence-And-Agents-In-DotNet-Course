using FirstChatbot;
using FirstChatbot.Chatbots;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.ConfigureServices();

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<GenericChatBot>();
await chatClient.Run();