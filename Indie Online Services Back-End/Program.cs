using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End;
using Indie_Online_Services_Back_End.WebSocketStructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateDatabase();


builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.LoadGameSettings();
builder.CreateWebSocketClass();

WebApplication app = builder.Build();

app.CreateSettingloaderObject();
app.CreateWebSocketClassObject();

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
