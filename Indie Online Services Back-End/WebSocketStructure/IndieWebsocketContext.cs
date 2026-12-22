using Indie_Online_Services_Back_End.WebSocketStructure.Enums;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class IndieWebsocketContext
    {
        public MessageFunction Function { get; set; } = MessageFunction.C_Message;
        public required string Message { get; set; } = string.Empty;
    }
}
