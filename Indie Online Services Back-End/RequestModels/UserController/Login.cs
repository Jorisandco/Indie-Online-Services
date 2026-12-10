using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record LoginRequestModelRoute(
    [Required][FromRoute] string GameId
 );

public record LoginRequestModelBody(
    [Required][FromBody] string DisplayName,
    [Required][FromBody] string Password
 );

public record LoginReturnModel(
    [Required] Guid Playerid,
    [Required] string DisplayName
 );