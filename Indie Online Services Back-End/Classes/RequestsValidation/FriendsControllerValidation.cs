using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Classes.RequestsValidation
{
   public struct ValidationReturn()
    {
        public required bool Success { get; set; }
        public required string Message { get; set; }
    }

    public static class FriendsControllerValidation
    {
        public static async Task<ValidationReturn> DefaultFriendValidation(SettingsLoader settingsLoader, string gameId, IndieOnlineServicesContext context, Guid userid)
        {
            ValidationReturn doesGameExist = DoesGameExist(settingsLoader, gameId);
            ValidationReturn doesUserExist = await DoesUserExist(settingsLoader, gameId, context, userid);

            if (!doesGameExist.Success) return doesGameExist;
            if (!doesUserExist.Success) return doesUserExist;

            return new ValidationReturn { Success = true, Message = "Both game and user exist" };
        }

        public static ValidationReturn DoesGameExist(SettingsLoader settingsLoader, string gameId)
        {
            if (!settingsLoader.TryGetGameSettings(gameId, out var gamesettings)) return new ValidationReturn() { Success = false, Message = $"Game '{gameId}' not found or is disabled." };
            if (!gamesettings.Friends.Enabled) return new ValidationReturn() { Success = false, Message = "Friends are dissabled for this game" };

            return new ValidationReturn() { Message = "Friends and Game Enabled", Success = true };
        }

        public static async Task<ValidationReturn> DoesUserExist(SettingsLoader settingsLoader, string gameId, IndieOnlineServicesContext context, Guid userid)
        {
            if (userid == Guid.Empty) return new ValidationReturn() { Message = "user not logged in", Success = false };

            Users user = await context.users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => userid == u.user_id) ??
                new Users() { user_id = Guid.Empty, display_name = "user not found", is_online = false };

            if (user.user_id == Guid.Empty) new ValidationReturn() { Message = "user does not exist", Success = false };

            return new ValidationReturn() { Message = "User is Valid", Success = true};
        }
    }
}
