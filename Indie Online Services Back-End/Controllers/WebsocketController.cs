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
    public class WebSocketsController(ILogger<WebSocketsController> _logger, SettingsLoader _settingsLoader, IndieOnlineServicesContext context,WebsocketClass webclass) : ControllerBase
    {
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

            if (joinTransition == PresenceTransition.WentOnline)
            {
                await webclass.NotifyFriendsAsync(userId, PresenceTransition.WentOnline, HttpContext.RequestAborted);
            }

            try
            {
                CancellationToken ct = HttpContext.RequestAborted;
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);

                while (!result.CloseStatus.HasValue && result.MessageType != WebSocketMessageType.Close)
                {
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string fullText;
                        if (result.EndOfMessage)
                        {
                            fullText = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        }
                        else
                        {
                            using MemoryStream ms = new();
                            ms.Write(buffer, 0, result.Count);

                            while (!result.EndOfMessage && !result.CloseStatus.HasValue && result.MessageType != WebSocketMessageType.Close)
                            {
                                result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                                if (ms.Length + result.Count > bufferSize)
                                {
                                    throw new InvalidOperationException("WebSocket message exceeded maximum allowed size.");
                                }
                                ms.Write(buffer, 0, result.Count);
                            }

                            if (result.CloseStatus.HasValue || result.MessageType == WebSocketMessageType.Close)
                            {
                                break;
                            }

                            fullText = Encoding.UTF8.GetString(ms.ToArray());
                        }

                        await webclass.HandleRpcMessageAsync(fullText, webSocket, userId, settings, ct);
                    }

                    result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                }

                if (webSocket.State == WebSocketState.CloseReceived)
                {
                    WebSocketCloseStatus closeStatus = result.CloseStatus ?? WebSocketCloseStatus.NormalClosure;
                    await webSocket.CloseAsync(closeStatus, result.CloseStatusDescription, CancellationToken.None);
                }
            }
            catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug("WebSocket connection aborted for user {UserId} in game {GameId}.", userId, gameid);
            }
            finally
            {
                PresenceTransition leaveTransition = webclass.RemoveConnection(webSocket);

                if (leaveTransition == PresenceTransition.WentOffline)
                {
                    await context.users
                        .Where(u => u.user_id == userId)
                        .ExecuteUpdateAsync(u => u.SetProperty(uu => uu.is_online, false));

                    await webclass.NotifyFriendsAsync(userId, PresenceTransition.WentOffline);
                }

                webSocket.Dispose();
            }
        }
    }
}