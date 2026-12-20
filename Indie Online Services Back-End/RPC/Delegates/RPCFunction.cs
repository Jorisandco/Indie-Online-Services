using Indie_Online_Services_Back_End.RequestModels;

namespace Indie_Online_Services_Back_End.RPC.Delegates
{
    // the idea for this delegate is that it can hold an RPCHandler function
    public delegate Task<JsonRpcResponse?> RPCDelegate(JsonRpcRequest request, CancellationToken ct = default);
}
