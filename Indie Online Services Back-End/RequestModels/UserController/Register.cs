using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record RegisterRequestModel(
    [Required][FromRoute] string GameId
 );

public record RegisterRequestModelBody(
            [FromBody][Required][StringLength(25, MinimumLength = 4)] string DisplayName,
            [FromBody][Required][StringLength(40, MinimumLength = 4)] string Password,
            [FromBody][Required][StringLength(40, MinimumLength = 4)] string PasswordCheck
    );

public record RegisterReturnModel(
    [Required] Guid Playerid,
    [Required] string DisplayName
 );