namespace Indie_Online_Services_Back_End.RequestModels.JSON_RPC
{
    public sealed record JsonRpcError(
        int Code,
        string Message,
        object? Data = null
     );
}
