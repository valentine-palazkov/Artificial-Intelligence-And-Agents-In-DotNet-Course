using System.ClientModel;
using BlazorAI;
using BlazorAI.Components;
using BlazorAI.Services;
using BlazorAI.Services.Chatbots;
using ChatbotSimple.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<LmSettings>(builder.Configuration.GetSection("LmSettings"));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<IChatbot, RealChatbot>();
builder.Services.AddHttpClient();

builder.Services.AddTransient<FakeGetEmailService>();
builder.Services.AddTransient<EvaluateWeatherConditions>();
builder.Services.AddTransient<FakeSendEmailService>();
builder.Services.AddTransient<IWeatherService, WeatherAPIService>();

builder.Services.AddChatClient(sp =>
{
    var lmSettings = sp.GetRequiredService<IOptions<LmSettings>>().Value;
    var chatClient = new OpenAI.Chat.ChatClient(lmSettings.Model,
        new ApiKeyCredential(lmSettings.ApiKey), new OpenAIClientOptions
        {
            Endpoint = lmSettings.Endpoint
        }).AsIChatClient();

    return chatClient.AsBuilder()
        .ConfigureOptions(o =>
        {
            o.MaxOutputTokens = 2000;
            o.Temperature = 0.7f;
            o.Tools = [.. sp.GetTools()];
        })
        .UseFunctionInvocation(null, c =>
        {
            c.IncludeDetailedErrors = true;
        })
        .Use(async (messages,
            options,
            next,
            cancellationToken) =>
        {
            await next(messages, options, cancellationToken);
        })
        .Build();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
