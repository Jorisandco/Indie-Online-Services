using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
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
        ValidationReturn DefaultCheck = await FriendsControllerValidation.DefaultFriendValidation(settingsLoader, gameId, context, userid);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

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

        _logger.LogInformation($"FriendList send to {userid} Successfully");

        return Ok(friends);
    }

    [HttpPost("send-friend-request/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItem>>> SendFriendRequest([FromRoute] string gameId, [FromRoute] Guid userid, [FromBody] Guid AdresseeId)
    {
        if (userid == AdresseeId) return BadRequest("You cannot send a friend request to yourself.");

        ValidationReturn DefaultCheck = await FriendsControllerValidation.DefaultFriendValidation(settingsLoader, gameId, context, userid);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        bool alreadyExists = await context.friends.AnyAsync(f =>
        (f.RequesterId == userid && f.AddresseeId == AdresseeId) ||
        (f.RequesterId == AdresseeId && f.AddresseeId == userid));

        if (alreadyExists) return Conflict("A friend request or friendship already exists between these users.");

        bool sent = await webclass.SendFriendRequest(userid, AdresseeId);
        if (!sent)
        {
            _logger.LogWarning("Failed to send friend request from {RequesterId} to {AddresseeId}",userid,AdresseeId);
            return StatusCode(StatusCodes.Status502BadGateway, "Failed to dispatch friend request.");
        }

        await context.friends
            .AddAsync(new Friends() { RequesterId = userid,  AddresseeId = AdresseeId, Status = FriendshipStatus.pending });

        await context.SaveChangesAsync();

        bool success = await webclass.SendFriendRequest(userid, AdresseeId);

        _logger.LogInformation($"{userid} send friend request successfully");

        return Ok(success);
    }
}
