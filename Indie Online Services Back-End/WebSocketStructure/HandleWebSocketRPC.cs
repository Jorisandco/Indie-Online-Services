using Indie_Online_Services_Back_End.RequestModels;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.WebSocketStructure
{
    public class HandleWebSocketRPC
    {
        JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public async Task<bool> HandleSocketMessage(string jsonString)
        {
            JsonRpcRequest? request;
            try
            {
                request = JsonSerializer.Deserialize<JsonRpcRequest>(jsonString, JsonOptions);
            }
            catch (JsonException)
            {
                return false;
            }

            if (request is null || string.IsNullOrWhiteSpace(request.Method))
                return false;

            await HandleRPC(request);
            return true;
        }

        protected async Task<bool> HandleRPC(JsonRpcRequest RPCMessage)
        {
            string methodPrefix = RPCMessage.Method.Split('.')[0];

            return methodPrefix switch
            {
                "chat" => chatEvent(RPCMessage),
                "notification" => notificationEvent(RPCMessage),
                "event" => eventHandler(RPCMessage),
                _ => Task.FromResult(false)
            };
        }

        protected async Task<bool> chatEvent(JsonRpcRequest eventObject)
        {
            return true;
        }
    }
}