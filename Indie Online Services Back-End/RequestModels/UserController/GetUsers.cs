using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record GetUsersRequestModelRoute(
    [Required][FromRoute] string GameId
);
public record GetUsersRequestModelQuery(
    [Required][StringLength(25)][FromQuery]string DisplayName
 );

public record GetUsersReturnModel(
    [Required] Guid Playerid,
    [Required] string DisplayName,
    [Required] bool IsOnline
 );