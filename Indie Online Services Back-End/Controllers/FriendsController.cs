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
    [HttpGet("get-friends-list/{UserId:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItemReturnModel>>> GetFriendsList([FromRoute]FriendsListItemRequestModel request)
    {
        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.GameId, context, request.UserId);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        // get id's of friends
        List<Guid> friendIdList = await context.friends
            .Where(f => (f.AddresseeId == request.UserId || f.RequesterId == request.UserId) && f.Status == FriendshipStatus.accepted)
            .AsNoTracking()
            .Select(f => f.RequesterId == request.UserId ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItemReturnModel> friends = await context.users
            .Where(u => friendIdList.Contains(u.user_id))
            .AsNoTracking()
            .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        _logger.LogInformation($"FriendList send to {request.UserId} Successfully");

        return Ok(friends);
    }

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

    [HttpPost("send-friend-request/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<object>>> SendFriendRequest([FromRoute] SendFriendRequestModelRoute request, SendFriendRequestRequestModelBody body)
    {
        if (request.userid == body.AdresseeId) return BadRequest(new {message =  "You cannot send a friend request to yourself.", data = false });

        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.gameId, context, request.userid);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        bool alreadyExists = await context.friends.AnyAsync(f =>
        (f.RequesterId == request.userid && f.AddresseeId == body.AdresseeId) ||
        (f.RequesterId == body.AdresseeId && f.AddresseeId == request.userid));

        if (alreadyExists) return Conflict(new { message = "A friend request or friendship already exists between these users.", data = false });

        //bool sent = await webclass.SendFriendRequest(request.userid, body.AdresseeId, context);

        await context.friends
            .AddAsync(new Friends() { RequesterId = request.userid,  AddresseeId = body.AdresseeId, Status = FriendshipStatus.pending });

        await context.SaveChangesAsync();

        _logger.LogInformation($"{request.userid} send friend request successfully");

        return Ok(new { message = "Success", data = true });
    }

    [HttpDelete("delete-friend/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<object>>> DeleteFriend([FromRoute] DeleteFriendRequestModelRoute Routerequest, [FromQuery]DeleteFriendRequestModelQuery request)
    {
        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, Routerequest.gameId, context, Routerequest.userid);
        if (!DefaultCheck.Success) return BadRequest(new { message = DefaultCheck.Message, data = false });
        if (request.DeletingFriend == Guid.Empty) return BadRequest(new { message = "No FriendId Given", data = false });
        if (request.DeletingFriend == Routerequest.userid) return BadRequest(new { message = "You cannot remove yourself as a friend.", data = false });

        int rowsTotal = await context.friends
            .Where(f =>((f.RequesterId == Routerequest.userid && f.AddresseeId == request.DeletingFriend) || (f.RequesterId == request.DeletingFriend && f.AddresseeId == Routerequest.userid)))
            .ExecuteDeleteAsync();

        if (rowsTotal == 0) return NotFound(new { message = "Friendship not found.", data = false });

        return Ok(new { message = "FriendDeleted", data = true });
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
