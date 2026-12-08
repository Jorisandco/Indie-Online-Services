using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController
{
    public record SendFriendRequestRequestModel(
        [FromRoute] string gameId,
        [FromRoute] Guid userid,
        [FromBody] Guid AdresseeId
     );
    public record SendFriendRequestReturnModel(
        [Required] bool success,
        string message
     );
}
