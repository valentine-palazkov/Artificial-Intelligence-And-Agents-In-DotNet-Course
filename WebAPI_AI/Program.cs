using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using System.Text.Json.Serialization;
using WebAPI_AI;
using WebAPI_AI.Data;
using WebAPI_AI.Services.Chatbots;
using WebAPI_AI.Utilities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<LmSettings>(builder.Configuration.GetSection("LmSettings"));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddTransient<FakeGetEmailService>();
builder.Services.AddTransient<EvaluateWeatherConditions>();
builder.Services.AddTransient<FakeSendEmailService>();
builder.Services.AddTransient<IWeatherService, WeatherApiService>();
builder.Services.AddTransient<IChatClientFactory, ChatClientFactory>();
builder.Services.AddHttpClient();


builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddTransient<ChatOptions>(sp =>
{
    return new ChatOptions
    {
        Tools = [.. sp.GetTools()],
        Temperature = 0.7f, // Not so suitable for tool calling as 0.4f down below.
        MaxOutputTokens = 2000
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
