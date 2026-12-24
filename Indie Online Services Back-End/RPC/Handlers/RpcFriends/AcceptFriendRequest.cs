using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.DatabaseModels;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.RpcFriends
{
    [RpcMethod("Friends.AcceptRequest")]
    public class AcceptFriendRequest(SettingsLoader settingsLoader, IndieOnlineServicesContext context) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            AcceptFriendRequestModelRoute? Params = paramsElement.Deserialize<AcceptFriendRequestModelRoute>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            if (Params.Userid == Params.RequesterId) return new JsonRpcResponse() 
                { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "You cannot send a friend request to yourself." )};
            if (await context.friends.AnyAsync(f => ((f.AddresseeId == Params.Userid && f.RequesterId == Params.RequesterId) || (f.AddresseeId == Params.RequesterId && f.RequesterId == Params.Userid)) && f.Status == FriendshipStatus.accepted))
                return new JsonRpcResponse()
                { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "You are Already friends with this person") };

            ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Params.GameId, context, Params.Userid);
            if (!DefaultCheck.Success) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, DefaultCheck.Message) };

            int rows = await context.friends
                .Where(f => f.RequesterId == Params.RequesterId && f.AddresseeId == Params.Userid)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.accepted));

            if (rows == 0) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "No friend Request by this user exists") };

            JsonRpcResponse Response = new() { Id = request.Id, Result = new GenericResponse("Success", true)};

            return Response;
        }
    }
}
