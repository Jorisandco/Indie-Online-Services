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
    [RpcMethod("Friends.SendRequest")]
    public class SendFriendRequest(SettingsLoader settingsLoader, IndieOnlineServicesContext context, ILogger<GetFriendsList> _logger, IServiceScopeFactory scopeFactory, RpcMethods RPC) : IRPCHandler
    {
        private const string FriendRequestNotification = "Notifications.FriendRequest";

        public async Task<JsonRpcResponse?> Handle(JsonRpcRequest request, CancellationToken ct = default)
        {
            if (request.Params is not { ValueKind: JsonValueKind.Object } paramsElement)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            SendFriendRequestModelRoute? Params = paramsElement.Deserialize<SendFriendRequestModelRoute>();

            if (Params is null)
            {
                throw new JsonException("Missing or invalid params object.");
            }

            if (Params.Userid == Params.AdresseeId) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "You cannot send a friend request to yourself.") };

            ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Params.GameId, context, Params.Userid);
            if (!DefaultCheck.Success) return new JsonRpcResponse() { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, (DefaultCheck.Message)) };

            bool alreadyExists = await context.friends.AnyAsync(f =>
            (f.RequesterId == Params.Userid && f.AddresseeId == Params.AdresseeId) ||
            (f.RequesterId == Params.AdresseeId && f.AddresseeId == Params.Userid));

            if (alreadyExists) return new JsonRpcResponse()
            { Id = request.Id, Error = new JsonRpcError(RpcErrorCodes.InvalidRequest, "A friend request or friendship already exists between these users.") };

            //// call method for sending a notification
            //if (!RPC.Methods.TryGetValue(FriendRequestNotification, out RpcHandlerDescriptor? descriptor))
            //{
            //    _logger.LogWarning($"{FriendRequestNotification} method doesn't exist");
            //}
            //else
            //{
            //    await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            //    IRPCHandler handlerObject = (IRPCHandler)scope.ServiceProvider.GetRequiredService(descriptor.HandlerType);
            //    JsonRpcResponse? response = await handlerObject.Handle(request, ct);
            //}

            await context.friends
                .AddAsync(new Friends() { RequesterId = Params.Userid, AddresseeId = Params.AdresseeId, Status = FriendshipStatus.pending });

            await context.SaveChangesAsync();

            _logger.LogInformation($"{Params.Userid} send friend request successfully");

            JsonRpcResponse Response = new() { Id = request.Id, Result = new GenericResponse("success", true) };

            return Response;
        }
    }
}
