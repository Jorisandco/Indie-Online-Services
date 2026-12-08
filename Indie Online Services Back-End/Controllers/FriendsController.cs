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
[Route("api/[controller]/{gameId}")]
public class FriendsController(IndieOnlineServicesContext context, SettingsLoader settingsLoader, WebsocketClass webclass, ILogger<FriendsController> _logger) : ControllerBase
{
    [HttpGet("get-friends-list/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItemReturnModel>>> GetFriendsList(FriendsListItemRequestModel request)
    {
        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.GameId, context, request.userId);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        // get id's of friends
        List<Guid> friendIdList = await context.friends
            .Where(f => (f.AddresseeId == request.userId || f.RequesterId == request.userId) && f.Status == FriendshipStatus.accepted)
            .AsNoTracking()
            .Select(f => f.RequesterId == request.userId ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItemReturnModel> friends = await context.users
            .Where(u => friendIdList.Contains(u.user_id))
            .AsNoTracking()
            .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        _logger.LogInformation($"FriendList send to {request.userId} Successfully");

        return Ok(friends);
    }

    [HttpGet("get-friends-requests/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItemReturnModel>>> GetFriendsRequests(FriendsListItemRequestModel request)
    {
        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.GameId, context, request.userId);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        // get id's of friends
        List<Guid> friendRequests = await context.friends
            .Where(f => (f.AddresseeId == request.userId || f.RequesterId == request.userId) && f.Status == FriendshipStatus.pending)
            .AsNoTracking()
            .Select(f => f.RequesterId == request.userId ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItemReturnModel> friends = await context.users
            .Where(u => friendRequests.Contains(u.user_id))
            .AsNoTracking()
            .Select(u => new FriendsListItemReturnModel(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        _logger.LogInformation($"FriendList send to {request.userId} Successfully");

        return Ok(friends);
    }

    [HttpPost("send-friend-request/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<SendFriendRequestReturnModel>>> SendFriendRequest(SendFriendRequestRequestModel request)
    {
        if (request.userid == request.AdresseeId) return BadRequest("You cannot send a friend request to yourself.");

        ValidationReturn DefaultCheck = await ControllerValidation.DefaultFriendValidation(settingsLoader, request.gameId, context, request.userid);
        if (!DefaultCheck.Success) return BadRequest(DefaultCheck.Message);

        bool alreadyExists = await context.friends.AnyAsync(f =>
        (f.RequesterId == request.userid && f.AddresseeId == request.AdresseeId) ||
        (f.RequesterId == request.AdresseeId && f.AddresseeId == request.userid));

        if (alreadyExists) return Conflict("A friend request or friendship already exists between these users.");

        bool sent = await webclass.SendFriendRequest(request.userid, request.AdresseeId);
        if (!sent)
        {
            _logger.LogWarning($"Failed to send friend request from {request.userid} to {request.AdresseeId}");
            return StatusCode(StatusCodes.Status502BadGateway, "Failed to dispatch friend request.");
        }

        await context.friends
            .AddAsync(new Friends() { RequesterId = request.userid,  AddresseeId = request.AdresseeId, Status = FriendshipStatus.pending });

        await context.SaveChangesAsync();

        bool success = await webclass.SendFriendRequest(request.userid, request.AdresseeId);

        _logger.LogInformation($"{request.userid} send friend request successfully");

        return Ok(success);
    }
}
