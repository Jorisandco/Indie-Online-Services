using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Chat
{
    [RpcMethod("chat.send")]
    public class SendChatMessage(WebsocketClass webclass) : IRPCHandler
    {
        public async Task Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ChatMessageReceivedParams? Params = paramsElement.Deserialize<ChatMessageReceivedParams>();

            if(Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            List<WebSocketModel> recievers = webclass.GetChatRecipients(Params.SenderId, Params.Channel, null);

            IndieWebsocketContext ResponseObject = new() { Function = MessageFunction.C_Message, Message  = Params.Message };
            JsonRpcSuccessResponse response = new(request.Id, ResponseObject);
            string JSONrepsonse = JsonSerializer.Serialize(response);

            foreach (WebSocketModel recipient in recievers) {
                await webclass.SendRawJsonAsync(recipient.connection, JSONrepsonse, ct);
            }
        }
    }
}
