using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Indie_Online_Services_Back_End.Controllers
{
    [ApiController]
    public class WebSocketsController : ControllerBase
    {
        private readonly ILogger<WebSocketsController> _logger;
        private readonly SettingsLoader _settingsLoader;

        public WebSocketsController(ILogger<WebSocketsController> logger, SettingsLoader loader)
        {
            _logger = logger;
            _settingsLoader = loader;
        }

        [HttpGet("/ws/{gameid}")]
        public async Task Get([FromRoute] string gameid)
        {
            if (!_settingsLoader.TryGetGameSettings(gameid, out GameSpecificSettings? gameSettings) || gameSettings is null)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            int maxMessageBytes = gameSettings.Networking.MaxWebSocketMessageBytes;
            if (maxMessageBytes <= 0)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                return;
            }

            if (!HttpContext.WebSockets.IsWebSocketRequest)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
            _logger.LogInformation("WebSocket connection established for game {GameId}", gameid);
            await Echo(webSocket, maxMessageBytes);
        }

        private async Task Echo(WebSocket webSocket, int maxMessageBytes)
        {
            byte[] buffer = new byte[maxMessageBytes];

            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close || result.CloseStatus.HasValue)
                {
                    await webSocket.CloseAsync(
                        result.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                        result.CloseStatusDescription,
                        CancellationToken.None);
                    _logger.LogInformation("WebSocket connection closed");
                    break;
                }

                string receivedText = Encoding.UTF8.GetString(buffer, 0, result.Count);
                byte[] serverMsg = Encoding.UTF8.GetBytes($"Server: Hello. You said: {receivedText}");
                await webSocket.SendAsync(
                    new ArraySegment<byte>(serverMsg),
                    result.MessageType,
                    result.EndOfMessage,
                    CancellationToken.None);
            }
        }
    }
}