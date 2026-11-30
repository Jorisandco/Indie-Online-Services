using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Controllers;

[ApiController]
[Route("api/[controller]")]

public class FriendsController(IndieOnlineServicesContext context) : ControllerBase
{
    [HttpGet("get-friends-list/{userid:guid}")]
    public async Task<ActionResult<IEnumerable<FriendsListItem>>> GetFriendsList(Guid userid)
    {
        if (userid == Guid.Empty) return BadRequest("user not logged in");
        if (!await context.users.AnyAsync(u => u.user_id == userid)) return BadRequest("user does not exist");

        // get id's of friends
        List<Guid> friendIdList = await context.friends
            .Where(f => (f.AddresseeId == userid || f.RequesterId == userid) && f.Status == FriendshipStatus.accepted)
            .Select(f => f.RequesterId == userid ? f.AddresseeId : f.RequesterId)
            .ToListAsync();

        // find them in the user table 
        List<FriendsListItem> friends = await context.users
            .Where(u => friendIdList.Contains(u.user_id))
            .Select(u => new FriendsListItem(u.user_id, u.display_name, u.is_online))
            .ToListAsync();

        Users user = await context.users
            .FirstOrDefaultAsync(u => userid == u.user_id) ??
            new Users() { user_id = Guid.Empty, display_name = "user not found", is_online = false };

        Console.WriteLine($"FriendList send to {user.display_name} Successfully");

        return Ok(friends);
    }
}
