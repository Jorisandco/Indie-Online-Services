using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.WebSocketStructure.Methods.Abstraction;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using System.Reflection;

namespace Indie_Online_Services_Back_End.WebSocketStructure.Methods.Chat
{
    public class sendChatMessage : IHandler
    {
        public async Task<bool> HandleAsync(JsonRpcRequest context, WebsocketClass websocketObject)
        {
            SendChatParams? messageParams = context.Params?.Deserialize<SendChatParams>();
            if (messageParams is null)
                return false;

            List<WebSocketModel> connections = websocketObject.GetChatRecipients(
                sender,
                messageParams.Channel,
                messageParams.ReceiverId);


            return true;
        }
    }
}