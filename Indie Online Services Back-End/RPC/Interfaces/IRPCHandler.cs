using Indie_Online_Services_Back_End.RequestModels;

namespace Indie_Online_Services_Back_End.RPC.Interfaces
{
    public interface IRPCHandler
    {
        // this will hold everything that an rpc handler class need to hold
        Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default);
    }
}
