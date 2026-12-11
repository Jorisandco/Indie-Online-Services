using System.Net.WebSockets;

namespace Indie_Online_Services_Back_End.WebSocketStructure.websocketModel
{
    public class WebSocketModel
    {
        public Guid SessionId; // can be empty if not in a game
        public Guid PartyId;// can be empty if not it a party
        public Guid UserId; // always required
        public Guid? RecieverId;
        public string? team;
        public required string displayName; // always required
        public required string currentChannel; // should always be set
        public required WebSocket connection; // always required
        public required byte[] buffer; // idk might remove

        public SemaphoreSlim SendLock { get; } = new(1, 1);
        private bool _disposed;

        public WebSocketModel(Guid _sessionId, Guid _partyId, Guid _UserId, Guid? recieverId)
        {
            SessionId = _sessionId;
            PartyId = _partyId;
            UserId = _UserId;
            RecieverId = recieverId;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            SendLock.Dispose();
        }

        public bool IsDisposed => _disposed;
    };
}
