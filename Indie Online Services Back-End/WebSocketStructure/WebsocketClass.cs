using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class WebsocketClass
    {
        private readonly List<WebSocketModel> _connections = new();

        public void addConnection(WebSocket connection, Guid playerId, string displayname, byte[] buffer) { 
            _connections.Add(new WebSocketModel(playerId, displayname ,connection, buffer));
        }

        public void removeConnection(WebSocket connection) {
            WebSocketModel? connectionToDelete = _connections.Find(c => c.connection == connection);

            if (connectionToDelete is null) throw new Exception("Connection Does not exist");

            _connections.Remove(connectionToDelete);
        }

        public List<WebSocketModel> GetConnections()
        {
            return _connections;
        }

        public byte[] PackageMessage(MessageType type, MessageFunction function, string message)
        {
            IndieWebsocketContext MessageObject = new() { Type = type, Function = function, MessageData = message };
            string json = JsonSerializer.Serialize(MessageObject);
            
           return Encoding.UTF8.GetBytes(json);
        }

        public IndieWebsocketContext GetTranslation(string Message)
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

            if (chatMessage is null ||
                !chatMessage.TryGetValue("playerId", out string? rawPlayerId) ||
                !Guid.TryParse(rawPlayerId, out Guid playerId) ||
                playerId == Guid.Empty)
            {
                throw new Exception("Not a valid playerID.");
            }

            if (!chatMessage.TryGetValue("messageData", out string? messageData)) throw new KeyNotFoundException("Missing 'messageData' in chat message.");
            

            WebSocketModel? connection = _connections.Find(c => c.playerId == playerId);

            if (connection is null) throw new Exception("PlayerNotFound");

            string displayName = connection?.displayName ?? "Unknown";
            string messageTranslation = $"{displayName}: {messageData}";

            return new IndieWebsocketContext() { Type = MessageType.ChatMessage, Function = MessageFunction.None , MessageData = messageTranslation };
        }

        public async Task<bool> SendFriendRequest(Guid senderId, Guid userId)
        {
            WebSocketModel? user = _connections.Find(c => userId == c.playerId);
            WebSocketModel? sender = _connections.Find(c => senderId == c.playerId);

            if (sender is null || user is null || user.connection.State != WebSocketState.Open)
            {
                return false;
            }

            string message = $"{sender.displayName} Send you a friend Request";
            IndieWebsocketContext FriendRequestContext = new() { MessageData = message, Function = MessageFunction.N_FriendRequest, Type = MessageType.Notification };

            byte[] package = PackageMessage(FriendRequestContext.Type, FriendRequestContext.Function, FriendRequestContext.MessageData);

            await user.connection.SendAsync(new(package, 0 , package.Count()), WebSocketMessageType.Text, true, CancellationToken.None);

            return true;
        }
    }
}
