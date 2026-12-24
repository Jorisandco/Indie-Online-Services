using System.Net.WebSockets;
using System.Text;
using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Indie_Online_Services_Back_End.RPC;
using Indie_Online_Services_Back_End.RequestModels;
using System.Text.Json;
using Indie_Online_Services_Back_End.RPC.Delegates;
using Indie_Online_Services_Back_End.RPC.Interfaces;

namespace Indie_Online_Services_Back_End.Controllers
{
    [ApiController]
    public class WebSocketsController : ControllerBase
    {
        private readonly ILogger<WebSocketsController> _logger;
        private readonly SettingsLoader _settingsLoader;
        private readonly IndieOnlineServicesContext context;
        private readonly WebsocketClass webclass;
        private readonly RpcMethods methods;
        private readonly SemaphoreSlim ConnectionHandling = new(64, 64);
        private readonly SemaphoreSlim MessageThrottle = new(126);
        private readonly IServiceScopeFactory scopeFactory;

        public WebSocketsController(
            ILogger<WebSocketsController> logger,
            SettingsLoader loader,
            IndieOnlineServicesContext _context,
            WebsocketClass _webclass,
            RpcMethods _methods,
            IServiceScopeFactory _scopeFactory
            )
        {
            _logger = logger;
            _settingsLoader = loader;
            context = _context;
            webclass = _webclass;
            methods = _methods;
            scopeFactory = _scopeFactory;
        }

        //[HttpGet("/ws")]
        [HttpGet("/ws/{gameid}/{userId:guid}")] // create differnt path when Websocket Registration is done
        public async Task Get(CancellationToken Token, [FromRoute] string gameid, Guid userId)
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

            WebSocket webSocket;
            int bufferSize;
            byte[] buffer;

            await ConnectionHandling.WaitAsync();
            try
            {
                bufferSize = Math.Max(1024, settings.Networking.MaxWebSocketMessageBytes);
                buffer = new byte[bufferSize];

                webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
                PresenceTransition joinTransition = webclass.addConnection(
                    Guid.Empty, Guid.Empty, webSocket, userId, displayName, "all", buffer);
            }
            catch (Exception)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            finally
            {
                ConnectionHandling.Release();
            }

            try
            {
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), Token);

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
                                if (ms.Length > bufferSize)
                                {
                                    throw new InvalidOperationException("WebSocket message exceeded maximum allowed size.");
                                }

                                result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), Token);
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

                        await MessageThrottle.WaitAsync();
                        try
                        {
                            JsonRpcRequest? RPCMessage = JsonSerializer.Deserialize<JsonRpcRequest>(fullText);
                            _logger.LogWarning(fullText);

                            if (RPCMessage is null) throw new Exception("Invalid RPC message");

                            if (!methods.Methods.TryGetValue(RPCMessage.Method, out RpcHandlerDescriptor? descriptor)) throw new Exception("No method found");

                            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                            IRPCHandler HandleMessage = (IRPCHandler)scope.ServiceProvider.GetRequiredService(descriptor.HandlerType);

                            if (HandleMessage is null) throw new Exception("Invalid RPC method");

                            RPCDelegate Handle = HandleMessage.Handle;
                            await Handle(RPCMessage, Token);
                        }
                        catch (JsonException)
                        {
                            await webclass.SendRpcErrorAsync(webSocket, RpcErrorCodes.ParseError, "Parse error", null, Token);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error processing WebSocket message for user {UserId}.", userId);
                        }
                        finally
                        {
                            MessageThrottle.Release();
                        }
                    }

                    result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), Token);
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
                PresenceTransition leaveTransition = webclass.RemoveConnection(webSocket);

                webSocket.Dispose();
            }
        }
    }
}
    