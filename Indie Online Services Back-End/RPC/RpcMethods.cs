using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC.Interfaces;

namespace Indie_Online_Services_Back_End.RPC
{
    public class RpcMethods
    {
        public IReadOnlyDictionary<string, RpcHandlerDescriptor> Methods { get; }

        public RpcMethods(IEnumerable<RpcHandlerDescriptor> descriptors)
        {
            List<RpcHandlerDescriptor> descriptorList = descriptors.ToList();
            Console.WriteLine($"RpcMethods ctor received descriptors: {descriptorList.Count}");

            Dictionary<string, RpcHandlerDescriptor> map = new(StringComparer.Ordinal);

            foreach (RpcHandlerDescriptor descriptor in descriptorList)
            {
                map.Add(descriptor.MethodName, descriptor); // throws on duplicate method names
                Console.WriteLine($"Registering RPC method: '{descriptor.MethodName}' -> {descriptor.HandlerType.Name}");
            }

            Methods = map;
        }
    }
}