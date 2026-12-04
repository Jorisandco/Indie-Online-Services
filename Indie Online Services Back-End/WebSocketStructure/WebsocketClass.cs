using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class WebsocketClass(ILogger<WebsocketClass> _logger)
    {
        private List<WebSocketModel> _connections = new();
        private readonly string notifyChannel = "noti";
        private readonly string DefaultChannel = "all";


        public void addConnection(Guid PartyId, Guid GameID, WebSocket _connection, Guid playerId, string _displayname, string _currentChannel, byte[] _buffer) {
            _connections.Add(new WebSocketModel(GameID, PartyId, playerId, Guid.Empty) { displayName = _displayname, currentChannel = _currentChannel, connection = _connection, buffer = _buffer});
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

        public byte[] PackageMessage(IndieWebsocketContext MessageObject)
        {
            string json = JsonSerializer.Serialize(MessageObject);
            
           return Encoding.UTF8.GetBytes(json);
        }

        public IndieWebsocketContext GetTextMessageTranslation(string Message, GameSpecificSettings settings)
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

            if (chatMessage is null ||
                !chatMessage.TryGetValue("CurrentChannel", out string? Channel) ||
                Channel is null ||
                Channel == string.Empty ||
                settings.Gamechat.AllowedChannels.FindIndex(gc => gc == Channel) == -1
                )
            {
                throw new Exception("No channel set or channel is not allowed");
            }

            if (!chatMessage.TryGetValue("messageData", out string? messageData)) throw new KeyNotFoundException("Missing 'messageData' in chat message.");
            

            WebSocketModel? connection = _connections.Find(c => c.playerId == playerId);

            if (connection is null) throw new Exception("PlayerNotFound");

            string displayName = connection?.displayName ?? "Unknown";
            string messageTranslation = $"{displayName}: {messageData}";

            return new IndieWebsocketContext() { Type = MessageType.ChatMessage, Function = MessageFunction.None , MessageData = messageTranslation, PartyId = connection.PartyId, currentChannel = Channel, SessionId = connection.SessionId };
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
            IndieWebsocketContext FriendRequestContext = new() { MessageData = message, Function = MessageFunction.N_FriendRequest, Type = MessageType.Notification, currentChannel = notifyChannel };

            byte[] package = PackageMessage(FriendRequestContext);

            await user.connection.SendAsync(new(package, 0 , package.Count()), WebSocketMessageType.Text, true, CancellationToken.None);

            return true;
        }

        public bool SetChannel(Guid userId, string newChannel)
        {
            try
            {
                int ConnectionIndex = _connections.FindIndex(c => c.playerId == userId);
                WebSocketModel Connection = _connections[ConnectionIndex];
                if (ConnectionIndex == -1) throw new Exception("No player found in connections");
                Connection.currentChannel = newChannel;

                _connections[ConnectionIndex] = Connection;

                _logger.LogInformation($"User {Connection.displayName} switched to channel {newChannel}");

                return true;
            }
            catch (Exception ex) {
                _logger.LogWarning(ex.Message);
                return false;
            }
        }

        public async Task<bool> HandleMessage(IndieWebsocketContext Message, WebSocketReceiveResult result, GameSpecificSettings settings, Guid userId)
        {
            List<string> channels = settings.Gamechat.AllowedChannels;
            WebSocketModel? userConnection = _connections.Find(c => c.playerId == userId);
            List<WebSocketModel> IntendedRecievers = _connections.FindAll(c => c.SessionId == userConnection.SessionId).ToList();

            if (userConnection is null) { return false; }
            

            if (channels.Count == 1)
            {
                byte[] package = PackageMessage(new() { currentChannel = DefaultChannel, MessageData = Message.MessageData, Function = MessageFunction.None, PartyId = Guid.Empty, SessionId = userConnection.SessionId, Type = MessageType.ChatMessage }); // replace session Id 

                return await send(package, IntendedRecievers, result);
            }

            if(channels.FindIndex(c => c == userConnection.currentChannel) == -1) { return false; }

            bool success = false;
            switch (userConnection.currentChannel)
            {
                case "all":
                    string messageAll = $"(all) {Message.MessageData}";

                    byte[] package = PackageMessage(new() { currentChannel = DefaultChannel, MessageData = messageAll, Function = MessageFunction.None, PartyId = Guid.Empty, SessionId = userConnection.SessionId, Type = MessageType.ChatMessage }); // replace session Id 

                    success = await send(package, IntendedRecievers, result);
                    break;
                case "party":
                    string messageParty = $"(party) {Message.MessageData}";
                    List<WebSocketModel> IntendedRecieversParty = _connections.FindAll(ir => ir.PartyId == userConnection.PartyId).ToList();

                   byte[] packageParty = PackageMessage(new() { currentChannel = userConnection.currentChannel, MessageData = messageParty, Function = MessageFunction.None, PartyId = userConnection.PartyId, SessionId = userConnection.SessionId, Type = MessageType.ChatMessage });

                    success = await send(packageParty, IntendedRecieversParty, result);
                    break;
                case "team":
                    List<WebSocketModel> IntendedRecieversTeam = IntendedRecievers.FindAll(ir => ir.team == userConnection.team).ToList();

                    byte[] packageTeam = PackageMessage(new() { currentChannel = userConnection.currentChannel, MessageData = Message.MessageData, Function = MessageFunction.None, PartyId = userConnection.PartyId, SessionId = userConnection.SessionId, Type = MessageType.ChatMessage });

                    success = await send(packageTeam, IntendedRecieversTeam, result);
                    break;
                case "dirrectmessage":
                    string messagedm = $"(dm) {Message.MessageData}";

                    //List<WebSocketModel> IntendedRecieversdm = _connections.FindAll(ir => ir.RecieverId == userConnection.team).ToList();

                    //byte[] packagedm = PackageMessage(new() { currentChannel = userConnection.currentChannel, MessageData = Message.MessageData, Function = MessageFunction.None, PartyId = userConnection.PartyId, SessionId = userConnection.SessionId, Type = MessageType.ChatMessage });

                    //success = await send(packagedm, IntendedRecieversdm, result);

                    break;
                default:
                    return false;
            }



            return success;
        }

        private async Task<bool> send(byte[] Package, List<WebSocketModel> IntendedConnections, WebSocketReceiveResult result)
        {
            try
            {
                foreach (WebSocketModel c in IntendedConnections)
                {
                    await c.connection.SendAsync(new(Package, 0, Package.Length), result.MessageType, result.EndOfMessage, CancellationToken.None);
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex.Message);
                return false;
            }
        }
    }
}
