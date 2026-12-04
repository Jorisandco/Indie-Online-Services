using Indie_Online_Services_Back_End.WebSocketStructure.Enums;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class IndieWebsocketContext
    {
        public required string currentChannel { get; set; } = "all";
        public Guid? SessionId { get; set; }
        public Guid? PartyId { get; set; }
        public MessageType Type { get; set; } = MessageType.ChatMessage;
        public MessageFunction Function { get; set; } = MessageFunction.None;
        public required string MessageData { get; set; } = string.Empty;
    }
}
