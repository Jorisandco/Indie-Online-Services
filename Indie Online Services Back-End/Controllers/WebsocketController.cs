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
            if (!_settingsLoader.TryGetGameSettings(gameid, out GameSpecificSettings settings))
            {
                HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (userId == Guid.Empty)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            string? displayName = await context.users
                .AsNoTracking()
                .Where(u => u.user_id == userId)
                .Select(u => u.display_name)
                .FirstOrDefaultAsync();

            if (displayName is null)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            int bufferSize = Math.Max(1024, settings.Networking.MaxWebSocketMessageBytes);
            byte[] buffer = new byte[bufferSize];

            WebSocket webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
            webclass.addConnection(Guid.Empty, Guid.Empty, webSocket, userId, displayName, "all" ,buffer);

            try
            {
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(new(buffer), CancellationToken.None);
                while (!result.CloseStatus.HasValue)
                {
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        try
                        {
                            IndieWebsocketContext ChatMessage = webclass.GetTextMessageTranslation(Encoding.UTF8.GetString(buffer, 0, result.Count), settings);
                            _logger.LogInformation("Received from {GameId}: {Message}", gameid, ChatMessage.MessageData);

                            webclass.SetChannel(userId, ChatMessage.currentChannel);

                            await webclass.HandleMessage(ChatMessage, result, settings, userId);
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