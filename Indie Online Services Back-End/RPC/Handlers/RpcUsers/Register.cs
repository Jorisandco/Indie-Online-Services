using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.DatabaseModels;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.RPC.Handlers.RpcUsers
{
    [RpcMethod("Users.Register")]
    public class Register(SettingsLoader settingsLoader, IndieOnlineServicesContext context, ILogger<Register> _logger) : IRPCHandler
    {
        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            RegisterRequestModel? Params = paramsElement.Deserialize<RegisterRequestModel>(JsonRpcOption.Options);

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Params.GameId);

            if (!Game.Success) return new()
            { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, Game.Message) };
            if (Params.Password != Params.PasswordCheck) return new()
            { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "passwords are not Equal") };

            bool nameTaken = await context.users.AnyAsync(u => u.display_name == Params.DisplayName);
            if (nameTaken)
                return new()
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "Display name is already taken.") };

            Users newUser = new()
            {
                user_id = Guid.NewGuid(),
                display_name = Params.DisplayName,
                password = Encryption.HandlePasswordEncryp(Params.Password),
                is_online = false
            };

            await context.users
                .AddAsync(newUser);

            int NewRow = await context.SaveChangesAsync();

            if (NewRow <= 0)
            {
                _logger.LogWarning($"User Registration Failed user info name: {newUser.display_name}, created_id: {newUser.user_id}");
                return new()
                { Id = request.Id, Error = new(RpcErrorCodes.InvalidParams, "Something went wrong during registration.") };
            }


            return new() { Id = request.Id, Result = new RegisterReturnModel(newUser.user_id, newUser.display_name) };
        }
    }
}
