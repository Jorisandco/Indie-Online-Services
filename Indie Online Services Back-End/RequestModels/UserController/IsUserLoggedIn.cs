using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record IsUserLoggedInRequestModel(
    [Required][FromRoute] string GameId,
    [Required][FromRoute] Guid Playerid,
    string DisplayName
 );

public record IsUserLoggedInReturnModel(
    [Required] Guid Playerid,
    string DisplayName
 );