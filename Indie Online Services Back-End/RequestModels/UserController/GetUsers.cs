using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record GetUsersRequestModelRoute(
    [property: JsonPropertyName("gameid")] string GameId,
    [property: JsonPropertyName("displayname")][StringLength(25, MinimumLength =1)] string DisplayName
);

public record GetUsersReturnModel(
    [Required] Guid UserId,
    [Required] string DisplayName,
    [Required] bool IsOnline
 );