using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC
{
    public sealed class JsonRpcOption
    {
        public static JsonSerializerOptions Options { get; } = new()
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
        };
    }
}
