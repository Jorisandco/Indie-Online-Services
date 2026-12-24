using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Indie_Online_Services_Back_End.WebSocketStructure.Enums;
using Indie_Online_Services_Back_End.WebSocketStructure.websocketModel;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.RpcNotifications
{
    [RpcMethod("Notifications.FriendRequest")]
    public class FriendRequestNotification(WebsocketClass webclass, IndieOnlineServicesContext context) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            SendFriendRequestModelRoute? Params = paramsElement.Deserialize<SendFriendRequestModelRoute>(JsonRpcOption.Options);

            if(Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            List<WebSocketModel> recievers = webclass.GetChatRecipients(Params.Userid, "notification", Params.AdresseeId);

            GetUsersReturnModel user = await context.users
                .Where(u => u.user_id == Params.Userid)
                .AsNoTracking()
                .Select(u => new GetUsersReturnModel(u.user_id, u.display_name, u.is_online))
                .FirstAsync();

            string userInfoJson = JsonSerializer.Serialize<GetUsersReturnModel>(user, JsonRpcOption.Options);
            IndieWebsocketContext ResponseObject = new() { Function = MessageFunction.N_FriendRequest, Message = userInfoJson };
            JsonRpcResponse response = new() { Id  = request.Id, Result = ResponseObject };
            string JSONrepsonse = JsonSerializer.Serialize(response);

            foreach (WebSocketModel recipient in recievers) {
                await webclass.SendRawJsonAsync(recipient.connection, JSONrepsonse, ct);
            }

            return null;
        }
    }
}
