using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End;
using Indie_Online_Services_Back_End.WebSocketStructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateDatabase();

builder.Services.AddSingleton(b =>
{
    ILogger<SettingsLoader> logger = b.GetRequiredService<ILogger<SettingsLoader>>();
    IHostEnvironment env = b.GetRequiredService<IHostEnvironment>();
    string fileLocation = env.ContentRootPath + "/config/Game_configuration_settings.json";

    return new SettingsLoader(fileLocation ,logger);
});

builder.Services.AddSingleton(b => new WebsocketClass());


builder.Services.AddControllers();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

SettingsLoader settingsLoader = app.Services.GetRequiredService<SettingsLoader>();
WebsocketClass webclass = app.Services.GetRequiredService<WebsocketClass>();

bool loaded = await settingsLoader.InitializeAsync();
if (!loaded)
{
    app.Logger.LogWarning("Application started without valid game settings loaded.");
}

app.MigrateDb();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseWebSockets(new() { KeepAliveInterval = TimeSpan.FromSeconds(30) });

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
