using Indie_Online_Services_Back_End.RequestModels;

namespace Indie_Online_Services_Back_End.WebSocketStructure.Methods.Abstraction
{
    public interface IHandler
    {
        public Task<bool> HandleAsync(JsonRpcRequest context, WebsocketClass websocketObject, Guid UserID);
    }
}
