using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Chat
{
    [RpcMethod("Friends.Delete")]
    public class DeleteFriend(SettingsLoader settingsLoader, IndieOnlineServicesContext context, ILogger<GetFriendsList> _logger) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            DeleteFriendRequestModel? Params = paramsElement.Deserialize<DeleteFriendRequestModel>();

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Params.GameId, context, Params.Userid);
            if (!DefaultCheck.Success) return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, DefaultCheck.Message)};
            if (Params.DeletingFriend == Guid.Empty) return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(Message: "No FriendId Given",  Code: RpcErrorCodes.InvalidRequest) };
            if (Params.DeletingFriend == Params.Userid) return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(Message : "You cannot remove yourself as a friend.", Code: RpcErrorCodes.InvalidRequest) };

            int rowsTotal = await context.friends
                .Where(f => ((f.RequesterId == Params.Userid && f.AddresseeId == Params.DeletingFriend) || (f.RequesterId == Params.DeletingFriend && f.AddresseeId == Params.Userid)))
                .ExecuteDeleteAsync();

            if (rowsTotal == 0)  return new JsonRpcResponse() {Id = request.Id, Error = new JsonRpcError(Message: "Friendship not found.", Code: RpcErrorCodes.InvalidParams) }; 
            
            JsonRpcResponse Response = new() { Id = request.Id, Result = new { message = "FriendDeleted", data = true } };

            return Response;
        }
    }
}
