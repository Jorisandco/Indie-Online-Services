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
    public class WebsocketClass(ILogger<WebsocketClass> _logger)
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

        private static async Task SendRawJsonAsync(WebSocket socket, string json, CancellationToken ct)
        {
            if (socket.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, endOfMessage: true, ct);
        }
    }
}