using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController
{
    public record BlockFriendRequestModelRoute(
        [FromRoute][Required] string gameId,
        [FromRoute][Required] Guid userid
     );
    public record BlockFriendRequestModelQuery(
        [FromQuery][Required] Guid Friend
    );
}
