using Indie_Online_Services_Back_End.WebSocketStructure.Enums;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class IndieWebsocketContext
    {
        public MessageType Type { get; set; } = MessageType.ChatMessage;
        public MessageFunction Function { get; set; } = MessageFunction.None;
        public required string MessageData { get; set; } = string.Empty;
    }
}
