using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End;
using Indie_Online_Services_Back_End.WebSocketStructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateDatabase();
builder.LoadGameSettings();
builder.CreateWebSocketClass();
builder.CreatePartyObject();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

await app.InitializeSettingLoaderAsync();
app.WarmupSingletons();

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
