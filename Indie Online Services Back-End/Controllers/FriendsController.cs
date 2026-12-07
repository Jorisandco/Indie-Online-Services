using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModel;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers;

[ApiController]
[Route("api/[controller]/{gameId}")]
public class FriendsController(IndieOnlineServicesContext context, SettingsLoader settingsLoader, WebsocketClass webclass, ILogger<FriendsController> _logger) : ControllerBase
{
    [HttpGet("get-friends-list/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItem>>> GetFriendsList(string gameId, Guid userid)
    {
        if(!settingsLoader.TryGetGameSettings(gameId, out var gamesettings)) return NotFound(new { message = $"Game '{gameId}' not found or is disabled." });
        if(!gamesettings.Friends.Enabled) return NotFound(new {message = "Friends are dissabled for this game"});

        if (userid == Guid.Empty) return BadRequest("user not logged in");

        Users user = await context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => userid == u.user_id) ??
            new Users() { user_id = Guid.Empty, display_name = "user not found", is_online = false };

        if (user.user_id == Guid.Empty) return BadRequest("user does not exist");

        // get id's of friends
        List<Guid> friendIdList = await context.friends
            .Where(f => (f.AddresseeId == userid || f.RequesterId == userid) && f.Status == FriendshipStatus.accepted)
            .AsNoTracking()
            .Select(f => f.RequesterId == userid ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItem> friends = await context.users
            .Where(u => friendIdList.Contains(u.user_id))
            .AsNoTracking()
            .Select(u => new FriendsListItem(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        _logger.LogInformation($"FriendList send to {user.display_name} Successfully");

        return Ok(friends);
    }
}
