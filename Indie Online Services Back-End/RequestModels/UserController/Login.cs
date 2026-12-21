using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record LoginRequestModelRoute(
        [Required][property: JsonPropertyName("gameid")] string GameId,
        [Required][property: JsonPropertyName("displayname")] string DisplayName,
        [Required][property: JsonPropertyName("password")] string Password
 );

public record LoginRequestModelBody(

 );

public record LoginReturnModel(
    [Required] Guid UserId,
    [Required] string DisplayName
 );