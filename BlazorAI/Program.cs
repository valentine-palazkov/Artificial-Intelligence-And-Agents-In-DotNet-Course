using System.ClientModel;
using BlazorAI;
using BlazorAI.Components;
using BlazorAI.Data;
using BlazorAI.Services;
using BlazorAI.Services.Chatbots;
using ChatbotSimple.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<LmSettings>(builder.Configuration.GetSection("LmSettings"));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseSqlite("Data Source=mydb.db");
});

builder.Services.AddScoped<IPeopleService, PeopleService>();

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

builder.Services.AddTransient<ChatOptions>(sp => new ChatOptions
{
    MaxOutputTokens = 2000,
    Temperature = 0.7f,
    Tools = [.. sp.GetTools()]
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
