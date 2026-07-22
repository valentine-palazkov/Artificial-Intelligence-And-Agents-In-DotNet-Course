using Microsoft.Extensions.Configuration;

namespace FirstChatbot;

public static class LmSettingsExtensions
{
    public static LmSettings Load()
    {
        var configurationBuilder = new ConfigurationBuilder();
        configurationBuilder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        var configuration = configurationBuilder.Build();
        var lmSettings = configuration.GetSection("LmSettings").Get<LmSettings>();
        return lmSettings ?? throw new InvalidOperationException("LmSettings section is missing in appsettings.json");
    }
}