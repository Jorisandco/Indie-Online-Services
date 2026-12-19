using Indie_Online_Services_Back_End.RPC.Interfaces;

namespace Indie_Online_Services_Back_End.RPC
{
    // this class basically needs to make a giant dictionary and hold it with all the rpc methods 
    public class RpcMethods
    {
        // when class constructs load in methods
        public readonly IReadOnlyDictionary<string, IRPCHandler> Methods;
    }
}
