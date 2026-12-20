using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Chat
{
    [RpcMethod("Friends.Block")]
    public class BlockFriend(SettingsLoader settingsLoader, IndieOnlineServicesContext context) : IRPCHandler
    {
        private const string FriendRequestNotification = "Notifications.FriendRequest";

        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            BlockFriendRequestModelRoute? Params = paramsElement.Deserialize<BlockFriendRequestModelRoute>();

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            if (Params.Userid == Params.Friend) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "You can't block yourself") };

            ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Params.GameId, context, Params.Userid);
            if (!DefaultCheck.Success) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, DefaultCheck.Message) };

            int rows = await context.friends
                .Where(f => ((f.RequesterId == Params.Userid && f.AddresseeId == Params.Friend) || (f.RequesterId == Params.Friend && f.AddresseeId == Params.Userid)))
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.Blocked));

            if (rows == 0) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "User Doesn't exist") };

            if (await context.has_blocked.AnyAsync(hb => hb.UserId == Params.Userid && hb.BlockedId == Params.Friend)) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "user is already blocked") };

            await context.has_blocked
                .AddAsync(new HasBlocked { UserId = Params.Userid, BlockedId = Params.Friend });

            rows = await context.SaveChangesAsync();

            if (rows == 0)
            {
                if (!await context.has_blocked.AnyAsync(hb => hb.BlockedId == Params.Userid))
                {
                    rows = await context.friends
                        .Where(f => ((f.RequesterId == Params.Userid && f.AddresseeId == Params.Friend) || (f.RequesterId == Params.Friend && f.AddresseeId == Params.Userid)))
                        .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.accepted));
                }
                return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "Couldn't block user") };
            }

            JsonRpcResponse Response = new() { Id = request.Id, Result = new GenericResponse("success", true) };

            return Response;
        }
    }
}
