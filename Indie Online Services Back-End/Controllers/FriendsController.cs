using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Classes.RequestsValidation;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels.FriendsController;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers;

[ApiController]
[Route("api/[controller]/{GameId}")]
public class FriendsController(IndieOnlineServicesContext context, SettingsLoader settingsLoader, WebsocketClass webclass, ILogger<FriendsController> _logger) : ControllerBase
{
    [HttpGet("get-friends-requests/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItemReturnModel>>> GetFriendsRequests([FromRoute] FriendsListItemRequestModel request)
    {
        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.GameId, context, request.UserId);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        // get id's of friends
        List<Guid> friendRequests = await context.friends
            .Where(f => (f.AddresseeId == request.UserId) && f.Status == FriendshipStatus.pending)
            .AsNoTracking()
            .Select(f => f.RequesterId == request.UserId ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItemReturnModel> friends = await context.users
            .Where(u => friendRequests.Contains(u.user_id))
            .AsNoTracking()
            .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        _logger.LogInformation($"Friend Requests send to {request.UserId} Successfully");

        return Ok(friends);
    }

    [HttpPut("accept-friend-request/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<object>>> AcceptFriendRequest([FromRoute] AcceptFriendRequestModelRoute Routerequest, [FromQuery] AcceptFriendRequestModelQuery request)
    {
        if (Routerequest.userid == request.RequesterId) return BadRequest("You cannot send a friend request to yourself.");
        if (await context.friends.AnyAsync(f => ((f.AddresseeId == Routerequest.userid && f.RequesterId == request.RequesterId) || (f.AddresseeId == request.RequesterId && f.RequesterId == Routerequest.userid)) && f.Status == FriendshipStatus.accepted))
            return BadRequest(new { message = "You are Already friends with this person", data = false });

        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Routerequest.gameId, context, Routerequest.userid);
        if (!DefaultCheck.Success) return BadRequest(new {message = DefaultCheck.Message, data = false });

        int rows = await context.friends
            .Where(f => f.RequesterId == request.RequesterId && f.AddresseeId == Routerequest.userid)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.accepted));

        if (rows == 0) return NotFound(new { message = "No friend Request by this user exists", data = false });

        return Ok(new { message = "Success", data = true });
    }

    [HttpPut("block-friend/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<object>>> BlockFriend([FromRoute] BlockFriendRequestModelRoute Routerequest, [FromQuery] BlockFriendRequestModelQuery request)
    {
        if (Routerequest.userid == request.Friend) return BadRequest(new { message = "You cannot block yourself.", data = false });

        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Routerequest.gameId, context, Routerequest.userid);
        if (!DefaultCheck.Success) return BadRequest(new { message = DefaultCheck.Message, data = false });

        int rows = await context.friends
            .Where(f => ((f.RequesterId == Routerequest.userid && f.AddresseeId == request.Friend) || (f.RequesterId == request.Friend && f.AddresseeId == Routerequest.userid)))
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.Blocked));

        if (rows == 0) return NotFound(new { message = "User Doesn't exist", data = false });

        if (await context.has_blocked.AnyAsync(hb => hb.UserId == Routerequest.userid && hb.BlockedId == request.Friend)) return NotFound(new { message = "user is already blocked", data = false });

        await context.has_blocked
            .AddAsync(new HasBlocked { UserId = Routerequest.userid, BlockedId = request.Friend});

        rows = await context.SaveChangesAsync();

        if (rows == 0){
            if(!await context.has_blocked.AnyAsync(hb => hb.BlockedId == Routerequest.userid)){
                rows = await context.friends
                    .Where(f => ((f.RequesterId == Routerequest.userid && f.AddresseeId == request.Friend) || (f.RequesterId == request.Friend && f.AddresseeId == Routerequest.userid)))
                    .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.accepted));
            }
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Couldn't block user", data = false }); 
        }

        return Ok(new { message = "Success", data = true });
    }

    [HttpDelete("unblock-friend/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<object>>> UnblockFriend([FromRoute] BlockFriendRequestModelRoute Routerequest, [FromQuery] BlockFriendRequestModelQuery request)
    {
        if (Routerequest.userid == request.Friend) return BadRequest("You cannot unblock yourself.");

        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Routerequest.gameId, context, Routerequest.userid);
        if (!DefaultCheck.Success) return BadRequest(new { message = DefaultCheck.Message, data = false });

        if (!await context.has_blocked.AnyAsync(hb => hb.UserId == Routerequest.userid && hb.BlockedId == request.Friend)) return NotFound(new { message = "user is not blocked", data = false });

        int rows = await context.has_blocked
            .Where(hb => (hb.UserId == Routerequest.userid && hb.BlockedId == request.Friend))
            .ExecuteDeleteAsync();

        if (rows == 0) return NotFound(new { message = "User Doesn't exist", data = false });

        if (!await context.has_blocked.AnyAsync(hb => ((hb.BlockedId == Routerequest.userid && hb.UserId == request.Friend))))
        {
            rows = await context.friends
                .Where(f => ((f.RequesterId == Routerequest.userid && f.AddresseeId == request.Friend) || (f.RequesterId == request.Friend && f.AddresseeId == Routerequest.userid)))
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FriendshipStatus.accepted));

            if (rows == 0) return NotFound(new { message = "User Doesn't exist", data = false });
        }

        return Ok(new { message = "Success", data = true });
    }
}
