using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC.Interfaces;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Chat
{
    [RpcMethod("chat.send")]
    public class SendChatMessage : IRPCHandler
    {
        public async Task Handle(JsonRpcRequest request)
        {
            
        }
    }
}
