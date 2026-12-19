using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC.Interfaces;

namespace Indie_Online_Services_Back_End.RPC
{
    // this class basically needs to make a giant dictionary and hold it with all the rpc methods 
    public class RpcMethods
    {
        // when class constructs load in methods
        public IReadOnlyDictionary<string, IRPCHandler> Methods { get; }

        public RpcMethods(IServiceProvider services, IEnumerable<RpcHandlerDescriptor> descriptors)
        {
            Console.WriteLine($"RpcMethods ctor received descriptors: {descriptors.Count()}");
            Dictionary<string, IRPCHandler> map = new Dictionary<string, IRPCHandler>(StringComparer.Ordinal);

            foreach (RpcHandlerDescriptor descriptor in descriptors)
            {
                IRPCHandler handler = (IRPCHandler)services.GetRequiredService(descriptor.HandlerType);
                map.Add(descriptor.MethodName, handler); // throws on duplicate method names
                Console.WriteLine($"Registering RPC method: '{descriptor.MethodName}' -> {descriptor.HandlerType.Name}");
            }

            Methods = map;
        }
    }
}
