using System.Net.WebSockets;

namespace Indie_Online_Services_Back_End.WebSocketStructure.websocketModel
{
    public record WebSocketModel(
         Guid playerId,
         string displayName,
         WebSocket connection
    );
}
