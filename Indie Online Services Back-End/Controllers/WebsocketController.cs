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
            PresenceTransition joinTransition = webclass.addConnection(
                Guid.Empty, Guid.Empty, webSocket, userId, displayName, "all", buffer);

            if (joinTransition == PresenceTransition.WentOnline)
            {
                await context.users
                    .Where(u => u.user_id == userId)
                    .ExecuteUpdateAsync(u => u.SetProperty(uu => uu.is_online, true));

                await webclass.NotifyFriends(context, userId, MessageFunction.N_Online);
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
                            using var ms = new MemoryStream();
                            ms.Write(buffer, 0, result.Count);

                            while (!result.EndOfMessage && !result.CloseStatus.HasValue && result.MessageType != WebSocketMessageType.Close)
                            {
                                if (ms.Length > bufferSize)
                                {
                                    throw new InvalidOperationException("WebSocket message exceeded maximum allowed size.");
                                }

                                result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                                ms.Write(buffer, 0, result.Count);
                            }

                            if (result.CloseStatus.HasValue || result.MessageType == WebSocketMessageType.Close)
                            {
                                break;
                            }

                            if (ms.Length > bufferSize)
                            {
                                throw new InvalidOperationException("WebSocket message exceeded maximum allowed size.");
                            }

                            fullText = Encoding.UTF8.GetString(ms.ToArray());
                        }

                        try
                        {
                            IndieWebsocketContext chatMessage = webclass.GetTextMessageTranslation(fullText, settings, userId);
                            _logger.LogInformation("Received from {GameId}: {Message}", gameid, chatMessage.MessageData);

                            webclass.SetChannel(userId, chatMessage.currentChannel);
                            webclass.SetRecieverId(userId, chatMessage.RecieverId);

                            await webclass.HandleMessage(chatMessage, settings, userId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error processing WebSocket message for user {UserId}.", userId);
                        }
                    }

                    result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                }

                if (webSocket.State == WebSocketState.CloseReceived)
                {
                    WebSocketCloseStatus closeStatus = result.CloseStatus ?? WebSocketCloseStatus.NormalClosure;
                    await webSocket.CloseAsync(
                        closeStatus,
                        result.CloseStatusDescription,
                        CancellationToken.None);
                }
            }
            catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug("WebSocket connection aborted for user {UserId} in game {GameId}.", userId, gameid);
            }
            finally
            {
                PresenceTransition leaveTransition = webclass.removeConnection(webSocket);

                if (leaveTransition == PresenceTransition.WentOffline)
                {
                    await context.users
                        .Where(u => u.user_id == userId)
                        .ExecuteUpdateAsync(u => u.SetProperty(uu => uu.is_online, false));

                    await webclass.NotifyFriends(context, userId, MessageFunction.N_Offline);
                }

                webSocket.Dispose();
            }
        }
    }
}