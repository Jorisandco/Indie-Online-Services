using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class WebsocketClass(ILogger<WebsocketClass> _logger, IServiceScopeFactory _scopeFactory)
    {
        private readonly List<WebSocketModel> _connections = new();
        private readonly object _lock = new();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public PresenceTransition addConnection(
            Guid PartyId,
            Guid GameID,
            WebSocket _connection,
            Guid UserId,
            string _displayname,
            string _currentChannel,
            byte[] _buffer)
        {
            lock (_lock)
            {
                int previousCount = _connections.Count(c => c.UserId == UserId && !c.IsDisposed);

                WebSocketModel model = new(GameID, PartyId, UserId, null)
                {
                    displayName = _displayname,
                    currentChannel = _currentChannel,
                    connection = _connection,
                    buffer = _buffer
                };

                _connections.Add(model);

                int currentCount = _connections.Count(c => c.UserId == UserId && !c.IsDisposed);

                return (previousCount == 0 && currentCount > 0)
                    ? PresenceTransition.WentOnline
                    : PresenceTransition.None;
            }
        }

        public PresenceTransition RemoveConnection(WebSocket webSocket)
        {
            Guid? affectedUserId = null;
            int remainingCount = 0;

            lock (_lock)
            {
                WebSocketModel? Connection = _connections.Find(c => ReferenceEquals(c.connection, webSocket));
                if (Connection is null)
                {
                    _logger.LogDebug("WebSocket connection was already removed.");
                    return PresenceTransition.None;
                }

                affectedUserId = Connection.UserId;
                Connection.Dispose();
                _connections.Remove(Connection);

                remainingCount = _connections.Count(c => c.UserId == affectedUserId.Value && !c.IsDisposed);
            }

            return remainingCount == 0
                ? PresenceTransition.WentOffline
                : PresenceTransition.None;
        }

        public async Task HandleRpcMessageAsync(
                string rawJson,
                WebSocket senderSocket,
                Guid senderUserId,
                GameSpecificSettings settings,
                CancellationToken ct = default)
        {
            JsonRpcRequest? request;
            try
            {
                request = JsonSerializer.Deserialize<JsonRpcRequest>(rawJson, JsonOptions);
            }
            catch (JsonException)
            {
                JsonRpcResponse ErrorResponse = new("2.0", null, null, new JsonRpcError(RpcErrorCodes.ParseError, "Invalid JSON"));
                await SendRawJsonAsync(senderSocket, JsonSerializer.Serialize(ErrorResponse), ct);

                return;
            }

            if (request is null || request.JsonRpc != "2.0" || string.IsNullOrWhiteSpace(request.Method))
            {
                if (HasValidId(request?.Id)) {
                    await SendResponseAsync(senderSocket, request!.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.InvalidRequest, "Invalid JSON-RPC 2.0 request"), ct: ct);
                }
                return;
            }

            bool hasId = HasValidId(request.Id);

            WebSocketModel? Sender;
            lock (_lock)
            {
                Sender = _connections.Find(c => ReferenceEquals(c.connection, senderSocket) && !c.IsDisposed);
            }

            if (Sender is null)
            {
                if (hasId)
                {
                    await SendResponseAsync(senderSocket, request.Id!.Value,
                                        error: new JsonRpcError(RpcErrorCodes.InternalError, "Connection not registered"), ct: ct);
                }
                return;
            }

            try
            {
                switch (request.Method)
                {
                    case "chat.send":
                        await HandleChatSendAsync(request, Sender, settings, hasId, ct);
                        break;
                    case "party.setGameMode":
                        await HandlePartySetGameModeAsync(request, Sender, hasId, ct);
                        break;
                    default:
                        if (hasId)
                        {
                            await SendResponseAsync(senderSocket, request.Id!.Value,
                                error: new JsonRpcError(RpcErrorCodes.MethodNotFound, $"Unknown method '{request.Method}'"), ct: ct);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing RPC method {Method} for user {UserId}", request.Method, senderUserId);
                if (hasId)
                {
                    await SendResponseAsync(senderSocket, request.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.InternalError, "Internal server error"), ct: ct);
                }
            }
        }

        private async Task HandleChatSendAsync(
            JsonRpcRequest request,
            WebSocketModel senderConn,
            GameSpecificSettings settings,
            bool hasId,
            CancellationToken ct
       )
        {
            SendChatParams? p = request.Params?.Deserialize<SendChatParams>(JsonOptions);
            if (p is null || string.IsNullOrWhiteSpace(p.Channel) || string.IsNullOrWhiteSpace(p.Message))
            {
                if (hasId)
                {
                    await SendResponseAsync(senderConn.connection, request.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.InvalidParams, "channel and message are required"), ct: ct);
                }
                return;
            }

            if (!settings.Gamechat.AllowedChannels.Contains(p.Channel))
            {
                if (hasId)
                {
                    await SendResponseAsync(senderConn.connection, request.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.InvalidParams, $"Channel '{p.Channel}' is not allowed"), ct: ct);
                }
                return;
            }

            List<WebSocketModel> recipients = GetChatRecipients(senderConn, p.Channel, p.ReceiverId);

            ChatMessageReceivedParams Push = new(
                    Channel: p.Channel,
                    SenderId: senderConn.UserId,
                    SenderName: senderConn.displayName ?? "Unkown",
                    Message: p.Message
                );

            await PushNotificationAsync(recipients, "chat.messageReceived", Push, ct);

            if (hasId)
            {
                await SendResponseAsync(senderConn.connection, request.Id!.Value,
                    result: new { delivered = true }, ct: ct);
            }
        }

        private async Task HandlePartySetGameModeAsync(
        JsonRpcRequest request,
        WebSocketModel Sender,
        bool hasId,
        CancellationToken ct)
        {
            SetPartyGameModeParams? p = request.Params?.Deserialize<SetPartyGameModeParams>(JsonOptions);
            if (p is null || p.PartyId == Guid.Empty || string.IsNullOrWhiteSpace(p.GameMode))
            {
                if (hasId)
                {
                    await SendResponseAsync(Sender.connection, request.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.InvalidParams, "partyId and gameMode are required"), ct: ct);
                }
                return;
            }

            bool isLeader = Sender.PartyId == p.PartyId;
            if (!isLeader)
            {
                if (hasId)
                {
                    await SendResponseAsync(Sender.connection, request.Id!.Value,
                        error: new JsonRpcError(RpcErrorCodes.Forbidden, "Only the party leader can change the game mode"), ct: ct);
                }
                return;
            }

            List<WebSocketModel> partyMembers;
            lock (_lock)
            {
                partyMembers = _connections
                    .Where(c => !c.IsDisposed && c.PartyId == p.PartyId)
                    .ToList();
            }

            var eventPayload = new PartyGameModeChangedParams(
                PartyId: p.PartyId,
                GameMode: p.GameMode,
                ChangedByUserId: Sender.UserId
            );

            await PushNotificationAsync(partyMembers, "party.gameModeChanged", eventPayload, ct);

            if (hasId)
            {
                await SendResponseAsync(Sender.connection, request.Id!.Value,
                    result: new { ok = true, gameMode = p.GameMode }, ct: ct);
            }
        }

        public async Task NotifyFriends(Guid userId, MessageFunction function, CancellationToken ct = default)
        {
            try
            {
                if (function is not (MessageFunction.N_Online or MessageFunction.N_Offline))
                {
                    return;
                }

                await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
                IndieOnlineServicesContext context = scope.ServiceProvider.GetRequiredService<IndieOnlineServicesContext>();

                string displayName = await context.users
                    .AsNoTracking()
                    .Where(u => u.user_id == userId)
                    .Select(u => u.display_name)
                    .FirstOrDefaultAsync(ct) ?? string.Empty;

                List<Guid> friendIds = await context.friends
                    .AsNoTracking()
                    .Where(f => (f.AddresseeId == userId || f.RequesterId == userId) && f.Status == FriendshipStatus.accepted)
                    .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                    .Distinct()
                    .ToListAsync(ct);

                List<WebSocketModel> targets;
                lock (_lock)
                {
                    targets = _connections
                        .Where(c => !c.IsDisposed && friendIds.Contains(c.UserId))
                        .ToList();
                }

                string method = function == MessageFunction.N_Online ? "presence.online" : "presence.offline";
                var payload = new PresenceChangedParams(userId, displayName, function == MessageFunction.N_Online);

                await PushNotificationAsync(targets, method, payload, ct);
            }
            catch (Exception)
            {
                return;
            }
        }

        public async Task NotifyFriendsAsync(Guid userId, MessageFunction function, CancellationToken ct = default)
        {
            if (function is not (MessageFunction.N_Online or MessageFunction.N_Offline))
            {
                return;
            }

            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            IndieOnlineServicesContext context = scope.ServiceProvider.GetRequiredService<IndieOnlineServicesContext>();

            string displayName = await context.users
                .AsNoTracking()
                .Where(u => u.user_id == userId)
                .Select(u => u.display_name)
                .FirstOrDefaultAsync(ct) ?? string.Empty;

            List<Guid> friendIds = await context.friends
                .AsNoTracking()
                .Where(f => (f.AddresseeId == userId || f.RequesterId == userId) && f.Status == FriendshipStatus.accepted)
                .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                .Distinct()
                .ToListAsync(ct);

            List<WebSocketModel> targets;
            lock (_lock)
            {
                targets = _connections
                    .Where(c => !c.IsDisposed && friendIds.Contains(c.UserId))
                    .ToList();
            }

            string method = function == MessageFunction.N_Online ? "presence.online" : "presence.offline";
            var payload = new PresenceChangedParams(userId, displayName, function == MessageFunction.N_Online);

            await PushNotificationAsync(targets, method, payload, ct);
        }

        public async Task<bool> SendFriendRequestAsync(Guid senderUserId, Guid targetUserId, CancellationToken ct = default)
        {
            List<WebSocketModel> Target;
            lock (_lock)
            {
                Target = _connections
                    .Where(c => !c.IsDisposed && c.UserId == targetUserId && c.connection.State == WebSocketState.Open)
                    .ToList();
            }

            if (Target.Count == 0)
            {
                return false;
            }

            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            IndieOnlineServicesContext context = scope.ServiceProvider.GetRequiredService<IndieOnlineServicesContext>();

            FriendsListItemReturnModel? sender = await context.users
                .AsNoTracking()
                .Where(u => u.user_id == senderUserId)
                .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
                .FirstOrDefaultAsync(ct);

            if (sender is null)
            {
                return false;
            }

            await PushNotificationAsync(Target, "friend.requestReceived", sender, ct);
            return true;
        }

        public async Task PushNotificationAsync(
        IEnumerable<WebSocketModel> recipients,
        string method,
        object paramsPayload,
        CancellationToken ct = default)
        {
            var notification = new JsonRpcNotification("2.0", method, paramsPayload);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(notification, JsonOptions));

            foreach (WebSocketModel target in recipients)
            {
                await SendToConnectionAsync(target, bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
            }
        }

        private List<WebSocketModel> GetChatRecipients(WebSocketModel sender, string channel, Guid? receiverId)
        {
            lock (_lock)
            {
                return channel switch
                {
                    "party" => _connections
                    .Where(c => !c.IsDisposed && c.PartyId != Guid.Empty && c.PartyId == sender.PartyId)
                    .ToList(),

                    "team" => _connections
                    .Where(c => !c.IsDisposed && c.SessionId == sender.SessionId && c.team == sender.team)
                    .ToList(),

                    "directmessage" => _connections
                        .Where(c => !c.IsDisposed &&
                                    (c.UserId == sender.UserId || (receiverId.HasValue && c.UserId == receiverId.Value)))
                        .ToList(),

                    _ => _connections
                        .Where(c => !c.IsDisposed && c.SessionId == sender.SessionId && c.SessionId == sender.SessionId)
                        .ToList()
                };
            }
        }

        private static bool HasValidId(JsonElement? id) => id is { ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined };

        private static async Task SendResponseAsync(
            WebSocket socket,
            JsonElement id,
            object? result = null,
            JsonRpcError? error = null,
            CancellationToken ct = default
        )
        {
            JsonRpcResponse response = new("2.0", id, result, error);
            string json = JsonSerializer.Serialize(response, JsonOptions);
            await SendRawJsonAsync(socket, json, ct);
        }

        private static async Task SendRawJsonAsync(WebSocket socket, string json, CancellationToken ct)
        {
            if (socket.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, endOfMessage: true, ct);
        }

        private async Task<bool> SendToConnectionAsync(
            WebSocketModel target,
            byte[] payload,
            WebSocketMessageType messageType,
            bool endOfMessage,
            CancellationToken cancellationToken)
        {
            if (target.IsDisposed || target.connection.State != WebSocketState.Open)
            {
                return false;
            }

            await target.SendLock.WaitAsync(cancellationToken);
            try
            {
                if (target.IsDisposed || target.connection.State != WebSocketState.Open)
                {
                    return false;
                }

                await target.connection.SendAsync(
                    new ArraySegment<byte>(payload, 0, payload.Length),
                    messageType,
                    endOfMessage,
                    cancellationToken);

                return true;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send WebSocket message to player {UserId}.", target.UserId);
                return false;
            }
            finally
            {
                try
                {
                    if (!target.IsDisposed)
                    {
                        target.SendLock.Release();
                    }
                }
                catch (ObjectDisposedException)
                { }
            }
        }
    }
}