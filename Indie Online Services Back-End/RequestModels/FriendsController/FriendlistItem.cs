using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController;

public record FriendsListItemRequestModel(
    [Required][FromRoute] string GameId,
    [Required][FromRoute] Guid UserId
 );

public record FriendsListItemReturnModel(
    [Required] Guid userId,
    [Required] string DisplayName,
    [Required] bool IsOnline
 );