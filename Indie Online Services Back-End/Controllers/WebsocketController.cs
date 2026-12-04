using System;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Indie_Online_Services_Back_End.Controllers
{
    [ApiController]
    public class WebSocketsController : ControllerBase
    {
        private readonly ILogger<WebSocketsController> _logger;
        private readonly SettingsLoader _settingsLoader;
        private readonly IndieOnlineServicesContext context;
        private readonly WebsocketClass webclass;

        public WebSocketsController(ILogger<WebSocketsController> logger, SettingsLoader loader, IndieOnlineServicesContext _context, WebsocketClass _webclass)
        {
            _logger = logger;
            _settingsLoader = loader;
            context = _context;
            webclass = _webclass;
        }

        //[HttpGet("/ws")]
        [HttpGet("/ws/{gameid}/{userId:guid}")]
        public async Task Get([FromRoute] string gameid, Guid userId)
        //public async Task Get()
        {
            if (!_settingsLoader.TryGetGameSettings(gameid, out GameSpecificSettings settings)) { return; }

           string? displayname = await context.users
                .AsNoTracking()
                .Where(u => u.user_id == userId)
                .Select(u => u.display_name)
                .FirstOrDefaultAsync();

            if (displayname == null) { return; }

            byte[] buffer = new byte[1024 * 4];
            WebSocket webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
            webclass.addConnection(webSocket, userId, displayname);

            try
            {
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(new(buffer), CancellationToken.None);
                while (!result.CloseStatus.HasValue)
                {
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        try
                        {
                            IndieWebsocketContext ChatMessage = webclass.GetTranslation(Encoding.UTF8.GetString(buffer, 0, result.Count));
                            _logger.LogInformation("Received from {GameId}: {Message}", gameid, ChatMessage.MessageData);
                            byte[] Package = webclass.PackageMessage(ChatMessage.Type, ChatMessage.Function, ChatMessage.MessageData);

                            foreach (WebSocketModel c in webclass.GetConnections())
                            {
                                await c.connection.SendAsync(new(Package, 0, Package.Length), result.MessageType, result.EndOfMessage, CancellationToken.None);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex.Message);
                        }
                    }

                    result = await webSocket.ReceiveAsync(new(buffer), CancellationToken.None);
                }

                await webSocket.CloseAsync(result.CloseStatus.Value, result.CloseStatusDescription, CancellationToken.None);
            }
            finally
            {
                webclass.removeConnection(webSocket);
                webSocket.Dispose();
            }
        }
    }
}