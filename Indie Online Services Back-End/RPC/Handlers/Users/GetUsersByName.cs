using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Users
{
    [RpcMethod("Users.GetUser")]
    public class GetUsersByName(SettingsLoader settingsLoader, IndieOnlineServicesContext context) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            GetUsersRequestModelRoute? Params = paramsElement.Deserialize<GetUsersRequestModelRoute>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn game = ControllerValidation.DoesGameExist(settingsLoader, Params.GameId);
            if (!game.Success)
                return new()
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, game.Message) };

            List<GetUsersReturnModel> foundUsers = await context.users
                .Where(u => u.display_name.Contains(Params.DisplayName) || u.display_name == Params.DisplayName) // or == searchName for exact match
                .Select(u => new GetUsersReturnModel(u.user_id, u.display_name, u.is_online))
                .ToListAsync();

            return new() { Id = request.Id, Result = foundUsers };
        }
    }
}
