using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.RpcUsers
{
    [RpcMethod("Users.IsLoggedIn")]
    public class IsLoggedInCheck(SettingsLoader settingsLoader, IndieOnlineServicesContext context) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            IsUserLoggedInRequestModel? Params = paramsElement.Deserialize<IsUserLoggedInRequestModel>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Params.GameId);

            if (!Game.Success) return new() { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, Game.Message) };

            IsUserLoggedInReturnModel? UserCheck = await context.users
                .Where(u => u.user_id == Params.UserId)
                .Select(u => new IsUserLoggedInReturnModel(u.user_id, u.display_name))
                .FirstOrDefaultAsync();

            if (UserCheck is null) return new() { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "no user?") };

            JsonRpcResponse Response = new() { Id = request.Id, Result = UserCheck };

            return Response;
        }
    }
}
