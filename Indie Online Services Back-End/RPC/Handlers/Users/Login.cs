using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.DatabaseModels;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.Users
{
    [RpcMethod("Users.Login")]
    public class Login(SettingsLoader settingsLoader, IndieOnlineServicesContext context) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            LoginRequestModelRoute? Params = paramsElement.Deserialize<LoginRequestModelRoute>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Params.GameId);

            if (!Game.Success) return new() 
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, Game.Message) };

            Users? user = await context.users
                .AsNoTracking()
                .Where(u => u.display_name == Params.DisplayName)
                .FirstOrDefaultAsync();

            if (user == null) return new() 
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "Wrong Login Info") };

            if (!Encryption.HandleIsValidPassword(user.password, Params.Password)) return new() 
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "Wrong Login Info") };

            LoginReturnModel? userInformation = new(user.user_id, user.display_name);

            return new() { Id = request.Id, Result = userInformation };
        }
    }
}
