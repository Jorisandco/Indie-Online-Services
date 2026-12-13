using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController
{
    public record DeleteFriendRequestModelRoute(
        [FromRoute][Required] string gameId,
        [FromRoute][Required] Guid userid
     );
    public record DeleteFriendRequestModelQuery(
        [FromQuery][Required] Guid DeletingFriend
    );
}
