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
    [RpcMethod("Friends.GetRequests")]
    public class GetFriendRequests(SettingsLoader settingsLoader, IndieOnlineServicesContext context, ILogger<GetFriendsList> _logger) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            FriendsListItemRequestModel? Params = paramsElement.Deserialize<FriendsListItemRequestModel>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Params.GameId, context, Params.UserId);
            if (!DefaultCheck.Success) return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, DefaultCheck.Message) };

            // get id's of friends
            List<Guid> friendRequests = await context.friends
                .Where(f => (f.AddresseeId == Params.UserId) && f.Status == FriendshipStatus.pending)
                .AsNoTracking()
                .Select(f => f.RequesterId == Params.UserId ? f.AddresseeId : f.RequesterId)
                .ToListAsync();

            // find them in the user table 
            List<FriendsListItemReturnModel> friends = await context.users
                .Where(u => friendRequests.Contains(u.user_id))
                .AsNoTracking()
                .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
                .ToListAsync();

            _logger.LogInformation($"Friend Requests send to {Params.UserId} Successfully");

            JsonRpcResponse Response = new() { Id = request.Id, Result = friends };

            return Response;
        }
    }
}
