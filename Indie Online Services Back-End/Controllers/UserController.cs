using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers;

[ApiController]
[Route("api/[controller]/{GameId}")]
public class UserController(IndieOnlineServicesContext context, SettingsLoader settingsLoader, ILogger<UserController> _logger) : ControllerBase
{
    [HttpGet("user-is-loggedin/{UserId:Guid}")] // just checks if it exists in db because expirable tokens aren't fun for games 
    public async Task<ActionResult<IEnumerable<IsUserLoggedInReturnModel>>> IsUserLoggedIn([FromRoute]IsUserLoggedInRequestModel Request)
    {
        ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Request.GameId);

        if (!Game.Success) return NotFound(Game.Message); 

        IsUserLoggedInReturnModel? UserCheck = await context.users
            .Where(u => u.user_id == Request.UserId)
            .Select(u => new IsUserLoggedInReturnModel(u.user_id, u.display_name))
            .FirstOrDefaultAsync();

        if(UserCheck is null) return NotFound();

        return Ok(UserCheck);
    }

    [HttpPost("login")]
    public async Task<ActionResult<IEnumerable<LoginReturnModel>>> Login([FromRoute]LoginRequestModelRoute Routerequest, LoginRequestModelBody request)
    {
        ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Routerequest.GameId);

        if (!Game.Success) return NotFound(Game.Message);

        Users? user = await context.users
            .AsNoTracking()
            .Where(u  => u.display_name == request.DisplayName)
            .FirstOrDefaultAsync();

        if(user == null) return NotFound();

        if (!Encryption.HandleIsValidPassword(user.password, request.Password)) return Unauthorized("Wrong Login Info");

        LoginReturnModel? userInformation = new(user.user_id, user.display_name);
            
        return Ok(userInformation);
    }

    [HttpPost("register")]
    public async Task<ActionResult<IEnumerable<RegisterReturnModel>>> Register([FromRoute]RegisterRequestModel Routerequest, RegisterRequestModelBody request)
    {
        ValidationReturn Game = ControllerValidation.DoesGameExist(settingsLoader, Routerequest.GameId);

        if (!Game.Success) return NotFound(Game.Message);
        if (request.Password != request.PasswordCheck) return BadRequest(new { message = "passwords are not Equal" });

        bool nameTaken = await context.users.AnyAsync(u => u.display_name == request.DisplayName);
        if (nameTaken)
            return Conflict(new { message = "Display name is already taken." });

        Users newUser = new() { 
            user_id = Guid.NewGuid(),
            display_name = request.DisplayName,
            password = Encryption.HandlePasswordEncryp(request.Password),
            is_online = false
        };

        await context.users
            .AddAsync(newUser);

        int NewRow = await context.SaveChangesAsync();

        if (NewRow <= 0){
            _logger.LogWarning($"User Registration Failed user info name: {newUser.display_name}, created_id: {newUser.user_id}");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Something went wrong during registration." });
        }

        return Ok(new RegisterReturnModel(newUser.user_id, newUser.display_name));
    }

    [HttpGet("get-users-by-name")]
    public async Task<ActionResult<List<GetUsersReturnModel>>> GetUsers([FromRoute]GetUsersRequestModelRoute Routerequest, [FromQuery]GetUsersRequestModelQuery request)
    {
        var game = ControllerValidation.DoesGameExist(settingsLoader, Routerequest.GameId);
        if (!game.Success)
            return NotFound(game.Message);

        List<GetUsersReturnModel> foundUsers = await context.users
            .Where(u => u.display_name.Contains(request.DisplayName) || u.display_name == request.DisplayName) // or == searchName for exact match
            .Select(u => new GetUsersReturnModel(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        return Ok(foundUsers);
    }
}