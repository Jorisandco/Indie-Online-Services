using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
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
    public class WebsocketClass(ILogger<WebsocketClass> _logger)
    {
        private readonly List<WebSocketModel> _connections = new();
        private readonly string notifyChannel = "noti";
        private readonly string DefaultChannel = "all";
        private readonly object _lock = new();

        public PresenceTransition addConnection(
            Guid PartyId,
            Guid GameID,
            WebSocket _connection,
            Guid playerId,
            string _displayname,
            string _currentChannel,
            byte[] _buffer)
        {
            lock (_lock)
            {
                int previousCount = _connections.Count(c => c.playerId == playerId && !c.IsDisposed);

                var model = new WebSocketModel(GameID, PartyId, playerId, null)
                {
                    displayName = _displayname,
                    currentChannel = _currentChannel,
                    connection = _connection,
                    buffer = _buffer
                };

                _connections.Add(model);

                int currentCount = _connections.Count(c => c.playerId == playerId && !c.IsDisposed);

                return (previousCount == 0 && currentCount > 0)
                    ? PresenceTransition.WentOnline
                    : PresenceTransition.None;
            }
        }

        public async Task NotifyFriends(IndieOnlineServicesContext context, Guid userId, MessageFunction function)
        {
            if (function != MessageFunction.N_Offline && function != MessageFunction.N_Online) {
                _logger.LogWarning("NotifyFriends function can only take MessageFunction.N_Offline or MessageFunction.N_Online other message functions aren't allowed");
                return;
            }

            string userName = await context.users
                    .AsNoTracking()
                    .Where(u => u.user_id == userId)
                    .Select(u => u.display_name)
                    .FirstOrDefaultAsync() ?? string.Empty;

            List<Guid> friends = await context.friends
                .AsNoTracking()
                .Where(f => (f.AddresseeId == userId || f.RequesterId == userId) && f.Status == FriendshipStatus.accepted)
                .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                .Distinct()
                .ToListAsync();

            List<WebSocketModel> friendConnections = new List<WebSocketModel>();
            lock (_lock)
            {
                foreach (Guid friendId in friends)
                {

                    WebSocketModel? connection = _connections.Find(c => c.playerId == friendId);
                    if (connection == null) continue;

                    friendConnections.Add(connection);
                }
            }
            string message = function == MessageFunction.N_Online ? $"{userName} is now online" : $"{userName} has gone offline";
            byte[] package = PackageMessage(new() { currentChannel = notifyChannel, Function = function, Type = MessageType.Notification, MessageData = message });

            await send(package, friendConnections);
        }

        public PresenceTransition removeConnection(WebSocket webSocket)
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

                affectedUserId = Connection.playerId;
                Connection.Dispose();
                _connections.Remove(Connection);

                remainingCount = _connections.Count(c => c.playerId == affectedUserId.Value && !c.IsDisposed);
            }

            return remainingCount == 0
                ? PresenceTransition.WentOffline
                : PresenceTransition.None;
        }

        public List<WebSocketModel> GetConnections()
        {
            lock (_lock)
            {
                return _connections.ToList();
            }
        }

        public byte[] PackageMessage(IndieWebsocketContext MessageObject)
        {
            string json = JsonSerializer.Serialize(MessageObject);
            return Encoding.UTF8.GetBytes(json);
        }

        public IndieWebsocketContext GetTextMessageTranslation(string Message, GameSpecificSettings settings, Guid playerId)
        {
            if (string.IsNullOrWhiteSpace(Message))
            {
                throw new ArgumentException("Message cannot be empty.", nameof(Message));
            }

            Dictionary<string, string>? chatMessage;

            try
            {
                chatMessage = JsonSerializer.Deserialize<Dictionary<string, string>>(Message);
            }
            catch (JsonException ex)
            {
                throw new FormatException("Invalid JSON message format.", ex);
            }

            if (chatMessage is null || playerId == Guid.Empty)
            {
                throw new Exception("Not a valid playerID.");
            }

            if (!chatMessage.TryGetValue("currentChannel", out string? Channel) ||
                string.IsNullOrEmpty(Channel) ||
                settings.Gamechat.AllowedChannels.FindIndex(gc => gc == Channel) == -1)
            {
                throw new Exception("No channel set or channel is not allowed");
            }

            chatMessage.TryGetValue("RecieverId", out string? _ReceiverId);

            if (!chatMessage.TryGetValue("messageData", out string? messageData))
            {
                throw new KeyNotFoundException("Missing 'messageData' in chat message.");
            }

            WebSocketModel? connection;
            lock (_lock)
            {
                connection = _connections.Find(c => c.playerId == playerId);
            }

            if (connection is null)
            {
                throw new Exception("PlayerNotFound");
            }

            string displayName = connection.displayName ?? "Unknown";
            string messageTranslation = $"{displayName}: {messageData}";

            return new IndieWebsocketContext
            {
                Type = MessageType.ChatMessage,
                Function = MessageFunction.None,
                MessageData = messageTranslation,
                currentChannel = Channel,
                RecieverId = _ReceiverId
            };
        }

        public async Task<bool> SendFriendRequest(Guid Sender, Guid userId, IndieOnlineServicesContext context)
        {
            WebSocketModel? user;

            lock (_lock)
            {
                user = _connections.Find(c => c.playerId == userId);
            }

            if (user is null || user.connection.State != WebSocketState.Open)
            {
                return false;
            }

            FriendsListItemReturnModel? sender = await context.users
                .Where(u => u.user_id == Sender)
                .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
                .FirstOrDefaultAsync();

            if (sender is null) return false;
            string UserSenderData = Newtonsoft.Json.JsonConvert.SerializeObject(sender);
            string message = UserSenderData ?? $"{sender.DisplayName} sent you a friend request";

            IndieWebsocketContext friendRequestContext = new()
            {
                MessageData = message,
                Function = MessageFunction.N_FriendRequest,
                Type = MessageType.Notification,
                currentChannel = notifyChannel
            };

            byte[] package = PackageMessage(friendRequestContext);

            return await SendToConnectionAsync(
                user,
                package,
                WebSocketMessageType.Text,
                endOfMessage: true,
                CancellationToken.None);
        }

        public bool SetChannel(Guid userId, string newChannel)
        {
            lock (_lock)
            {
                int connectionIndex = _connections.FindIndex(c => c.playerId == userId);
                if (connectionIndex == -1)
                {
                    _logger.LogWarning("No player {UserId} found in connections when setting channel {Channel}.", userId, newChannel);
                    return false;
                }

                WebSocketModel connection = _connections[connectionIndex];
                connection.currentChannel = newChannel;
                _connections[connectionIndex] = connection;

                _logger.LogInformation("User {DisplayName} switched to channel {Channel}", connection.displayName, newChannel);
                return true;
            }
        }

        public void SetRecieverId(Guid userId, string? RecieverId)
        {
            if (!Guid.TryParse(RecieverId, out Guid reciever))
            {
                return;
            }

            lock (_lock)
            {
                int requestUserIndex = _connections.FindIndex(c => c.playerId == userId);
                if (requestUserIndex != -1)
                {
                    _connections[requestUserIndex].RecieverId = reciever;
                }
            }
        }

        public async Task<bool> HandleMessage(IndieWebsocketContext Message, GameSpecificSettings settings, Guid userId)
        {
            List<string> channels = settings.Gamechat.AllowedChannels;
            WebSocketModel? userConnection;
            List<WebSocketModel> intendedReceivers;

            lock (_lock)
            {
                userConnection = _connections.Find(c => c.playerId == userId);
                if (userConnection is null)
                {
                    return false;
                }

                intendedReceivers = _connections.FindAll(c => c.SessionId == userConnection.SessionId).ToList();
            }

            if (channels.Count == 1)
            {
                byte[] package = PackageMessage(new()
                {
                    currentChannel = DefaultChannel,
                    MessageData = Message.MessageData,
                    Function = MessageFunction.None,
                    Type = MessageType.ChatMessage
                });

                return await send(package, intendedReceivers);
            }

            if (channels.FindIndex(c => c == userConnection.currentChannel) == -1)
            {
                return false;
            }

            bool success = false;
            switch (userConnection.currentChannel)
            {
                case "all":
                    string messageAll = $"(all) {Message.MessageData}";
                    byte[] packageAll = PackageMessage(new()
                    {
                        currentChannel = DefaultChannel,
                        MessageData = messageAll,
                        Function = MessageFunction.None,
                        Type = MessageType.ChatMessage
                    });

                    success = await send(packageAll, intendedReceivers);
                    _logger.LogInformation("AllChat sent: {Success}", success);
                    break;

                case "party":
                    string messageParty = $"(party) {Message.MessageData}";
                    List<WebSocketModel> intendedReceiversParty;
                    lock (_lock)
                    {
                        intendedReceiversParty = _connections
                            .FindAll(ir => ir.PartyId != Guid.Empty && ir.PartyId == userConnection.PartyId)
                            .ToList();
                    }

                    byte[] packageParty = PackageMessage(new()
                    {
                        currentChannel = userConnection.currentChannel,
                        MessageData = messageParty,
                        Function = MessageFunction.None,
                        Type = MessageType.ChatMessage
                    });

                    success = await send(packageParty, intendedReceiversParty);
                    _logger.LogInformation("Party message sent: {Success}", success);
                    break;

                case "team":
                    List<WebSocketModel> intendedReceiversTeam = intendedReceivers
                        .FindAll(ir => ir.team == userConnection.team)
                        .ToList();

                    byte[] packageTeam = PackageMessage(new()
                    {
                        currentChannel = userConnection.currentChannel,
                        MessageData = Message.MessageData,
                        Function = MessageFunction.None,
                        Type = MessageType.ChatMessage
                    });

                    success = await send(packageTeam, intendedReceiversTeam);
                    _logger.LogInformation("Team message sent: {Success}", success);
                    break;

                case "dirrectmessage":
                    string messagedm = $"(dm) {Message.MessageData}";
                    List<WebSocketModel> intendedReceiversDm;
                    lock (_lock)
                    {
                        intendedReceiversDm = _connections
                            .FindAll(ir => userConnection.RecieverId.HasValue && ir.playerId == userConnection.RecieverId.Value)
                            .ToList();
                    }

                    if (!intendedReceiversDm.Contains(userConnection))
                    {
                        intendedReceiversDm.Add(userConnection);
                    }

                    byte[] packagedm = PackageMessage(new()
                    {
                        currentChannel = userConnection.currentChannel,
                        MessageData = messagedm,
                        Function = MessageFunction.None,
                        Type = MessageType.ChatMessage
                    });

                    success = await send(packagedm, intendedReceiversDm);
                    _logger.LogInformation("DM sent: {Success}", success);
                    break;

                default:
                    return false;
            }

            return success;
        }

        private async Task<bool> send(byte[] Package, List<WebSocketModel> IntendedConnections)
        {
            bool allSucceeded = true;

            foreach (WebSocketModel c in IntendedConnections)
            {
                bool sent = await SendToConnectionAsync(
                    c,
                    Package,
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    CancellationToken.None);

                if (!sent)
                {
                    allSucceeded = false;
                }
            }

            return allSucceeded;
        }

        private async Task<bool> SendToConnectionAsync(
            WebSocketModel target,
            byte[] payload,
            WebSocketMessageType messageType = WebSocketMessageType.Text,
            bool endOfMessage = true,
            CancellationToken cancellationToken = default)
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
                _logger.LogWarning(ex, "Failed to send WebSocket message to player {PlayerId}.", target.playerId);
                return false;
            }
            finally
            {
                if (!target.IsDisposed)
                {
                    target.SendLock.Release();
                }
            }
        }
    }
}