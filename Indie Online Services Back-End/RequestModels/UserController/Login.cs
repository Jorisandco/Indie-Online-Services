using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record LoginRequestModel(
    [Required][FromRoute] string GameId,
    [Required]string DisplayName,
    [Required]string Password
 );

public record LoginReturnModel(
    [Required] Guid Playerid,
    [Required] string DisplayName
 );