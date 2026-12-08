using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers;

[ApiController]
[Route("api/[controller]/{gameId}")]
public class UserController(IndieOnlineServicesContext context, SettingsLoader settingsLoader, ILogger<FriendsController> _logger) : ControllerBase
{
    [HttpGet("user-is-loggedin/{userId:Guid}")]
    public async Task<ActionResult<IEnumerable<IsUserLoggedInReturnModel>>> IsUserLoggedIn(IsUserLoggedInRequestModel Request)
    {
        ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Request.GameId);

        if (!Game.Success) return NotFound(Game.Message); 

        IsUserLoggedInReturnModel? UserCheck = await context.users
            .Where(u => u.user_id == Request.Playerid)
            .Select(u => new IsUserLoggedInReturnModel(u.user_id, u.display_name))
            .FirstOrDefaultAsync();

        if(UserCheck is null) return NotFound();

        return Ok(UserCheck);
    }

    [HttpPost("login")]
    public async Task<ActionResult<IEnumerable<LoginReturnModel>>> Login(LoginRequestModel request)
    {
        ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, request.GameId);

        if (!Game.Success) return NotFound(Game.Message);

        Users? user = await context.users
            .AsNoTracking()
            .Where(u  => u.display_name == request.DisplayName)
            .FirstOrDefaultAsync();

        if(user == null) return NotFound();

        if (!Encryption.HandleIsValidPassword(user.password, request.Password)) return Unauthorized();

        LoginReturnModel? userInformation = new(user.user_id, user.display_name);
            
        return Ok(userInformation);
    }
}
