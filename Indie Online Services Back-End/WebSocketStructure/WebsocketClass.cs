using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class WebsocketClass(ILogger<WebsocketClass> _logger)
    {
        private readonly List<WebSocketModel> _connections = new();
        private readonly string notifyChannel = "noti";
        private readonly string DefaultChannel = "all";
        private readonly object _lock = new();

        public void addConnection(
            Guid PartyId,
            Guid GameID,
            WebSocket _connection,
            Guid playerId,
            string _displayname,
            string _currentChannel,
            byte[] _buffer)
        {
            var model = new WebSocketModel(GameID, PartyId, playerId, Guid.Empty)
            {
                displayName = _displayname,
                currentChannel = _currentChannel,
                connection = _connection,
                buffer = _buffer
            };

            lock (_lock)
            {
                _connections.Add(model);
            }
        }

        public bool removeConnection(WebSocket connection)
        {
            WebSocketModel? connectionToDelete;

            lock (_lock)
            {
                connectionToDelete = _connections.Find(c => c.connection == connection);
                if (connectionToDelete is null)
                {
                    _logger.LogDebug("WebSocket connection was already removed.");
                    return false;
                }

                _connections.Remove(connectionToDelete);
            }

            connectionToDelete.Dispose();
            return true;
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

        public async Task<bool> SendFriendRequest(Guid senderId, Guid userId)
        {
            WebSocketModel? user;
            WebSocketModel? sender;

            lock (_lock)
            {
                user = _connections.Find(c => c.playerId == userId);
                sender = _connections.Find(c => c.playerId == senderId);
            }

            if (sender is null || user is null || user.connection.State != WebSocketState.Open)
            {
                return false;
            }

            string message = $"{sender.displayName} sent you a friend request";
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

        public async Task<bool> HandleMessage(IndieWebsocketContext Message, WebSocketReceiveResult result, GameSpecificSettings settings, Guid userId)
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

                return await send(package, intendedReceivers, result);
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

                    success = await send(packageAll, intendedReceivers, result);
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

                    success = await send(packageParty, intendedReceiversParty, result);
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

                    success = await send(packageTeam, intendedReceiversTeam, result);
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

                    success = await send(packagedm, intendedReceiversDm, result);
                    _logger.LogInformation("DM sent: {Success}", success);
                    break;

                default:
                    return false;
            }

            return success;
        }

        private async Task<bool> send(byte[] Package, List<WebSocketModel> IntendedConnections, WebSocketReceiveResult result)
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