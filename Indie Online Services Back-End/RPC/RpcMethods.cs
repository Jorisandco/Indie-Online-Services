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
            Dictionary<string, RpcHandlerDescriptor> map = new(StringComparer.Ordinal);

            foreach (RpcHandlerDescriptor descriptor in descriptorList)
            {
                map.Add(descriptor.MethodName, descriptor); // throws on duplicate method names
            }

            Methods = map;
        }
    }
}