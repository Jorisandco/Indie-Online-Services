using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record RegisterRequestModel(
    [Required][FromRoute] string GameId,
    [Required][Range(8, 25)] string DisplayName,
    [Required][Range(8, 20)] string Password,
    [Required][Range(8, 20)] string PasswordCheck
 );

public record RegisterReturnModel(
    [Required] Guid Playerid,
    [Required] string DisplayName
 );