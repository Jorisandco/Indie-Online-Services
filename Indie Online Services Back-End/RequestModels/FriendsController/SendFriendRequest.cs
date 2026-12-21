using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController
{
    public record SendFriendRequestModelRoute(
        [Required][property: JsonPropertyName("gameid")] string GameId,
        [Required][property: JsonPropertyName("userid")] Guid Userid,
        [Required][property: JsonPropertyName("adresseeid")] Guid AdresseeId
     );
}
