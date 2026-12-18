using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.WebSocketStructure.Methods.Abstraction;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.WebSocketStructure.Methods.Chat
{
    public class sendChatMessage : IHandler
    {
        JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public async Task<bool> HandleAsync(JsonRpcRequest context, WebsocketClass websocketObject, Guid UserID)
        {
            SendChatParams? messageParams = null;

            if (context.Params is { ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined } element)
            {
                messageParams = element.Deserialize<SendChatParams>(JsonOptions);
            }

            if (messageParams is null)
                return false;

            WebSocketModel? sender = websocketObject.GetSelf(UserID);

            if (sender is null) return false;

            List<WebSocketModel> connections = websocketObject.GetChatRecipients(
                sender,
                messageParams.Channel,
                messageParams.ReceiverId
             );

            foreach (WebSocketModel connection in connections) {
                websocketObject.SendResponseAsync(connection.connection, context.Id);
            }

            return true;
        }
    }
}