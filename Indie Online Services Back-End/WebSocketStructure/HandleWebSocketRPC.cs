using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.WebSocketStructure.Methods.Abstraction;
using Indie_Online_Services_Back_End.WebSocketStructure.Methods.Chat;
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

        private readonly Dictionary<string, IHandler> _handlers = new(StringComparer.OrdinalIgnoreCase)
        {
            ["chat.send"] = new sendChatMessage()
        };

        public async Task<bool> HandleSocketMessage(string jsonString, Guid userId, WebsocketClass websocketObject)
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

            if (!_handlers.TryGetValue(request.Method, out IHandler? handler))
                return false;

            return await handler.HandleAsync(request, websocketObject, userId);
        }
    }
}