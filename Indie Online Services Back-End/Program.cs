using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.Settings;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContextPool<IndieOnlineServicesContext>(opt =>
    opt.UseNpgsql(DatabaseConnectionStringCreator.GetDatabaseConnetionString()));

builder.Services.AddSingleton<SettingsLoader>(b =>
{
    ILogger<SettingsLoader> logger = b.GetRequiredService<ILogger<SettingsLoader>>();
    IHostEnvironment env = b.GetRequiredService<IHostEnvironment>();
    string fileLocation = env.ContentRootPath + "/config/Game_configuration_settings.json";

    return new SettingsLoader(fileLocation ,logger);
});


builder.Services.AddControllers();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

SettingsLoader settingsLoader = app.Services.GetRequiredService<SettingsLoader>();
bool loaded = await settingsLoader.InitializeAsync();
if (!loaded)
{
    app.Logger.LogWarning("Application started without valid game settings loaded.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
