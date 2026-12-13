using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController
{
    public record SendFriendRequestModelRoute(
        [FromRoute][Required] string gameId,
        [FromRoute][Required] Guid userid
     );
    public record SendFriendRequestRequestModelBody(
        [FromBody][Required] Guid AdresseeId
    );
}
