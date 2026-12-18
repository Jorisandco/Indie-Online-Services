using System.Net.WebSockets;
using System.Text;
using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers
{
    [ApiController]
    public class WebSocketsController(ILogger<WebSocketsController> _logger, SettingsLoader _settingsLoader, IndieOnlineServicesContext context, WebsocketClass webclass) : ControllerBase
    {
        HandleWebSocketRPC socketHandler = new();
        private const int MaxConcurrentHandlersPerClient = 16;
        private SemaphoreSlim _semaphore = new(MaxConcurrentHandlersPerClient);

        [HttpGet("/ws/{gameid}/{userId:guid}")]
        public async Task Get([FromRoute] string gameid, Guid userId)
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
            PresenceTransition joinTransition = webclass.addConnection(
                Guid.Empty, Guid.Empty, webSocket, userId, displayName, "all", buffer);

            try
            {
                CancellationToken ct = HttpContext.RequestAborted;

                while (!ct.IsCancellationRequested)
                {
                    WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);

                    if (result.CloseStatus.HasValue || result.MessageType == WebSocketMessageType.Close)
                        break;

                    if (result.MessageType != WebSocketMessageType.Text) continue; // skip loop if not text

                    string message = Encoding.UTF8.GetString(buffer, 0, result.Count);

                    await _semaphore.WaitAsync(ct);

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await socketHandler.HandleSocketMessage(message, userId, webclass);
                        }
                        finally
                        {
                            _semaphore.Release();
                        }
                    });
                }
            }
            catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                // Normal disconnect
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "WebSocket loop error for user {UserId}", userId);
            }
            finally
            {
                webclass.RemoveConnection(webSocket);
                webSocket.Dispose();
            }
        }
    }
}