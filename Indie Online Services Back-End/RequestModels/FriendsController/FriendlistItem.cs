using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.FriendsController;

public record FriendsListItemRequestModel(
    [Required][property: JsonPropertyName("gameid")] string GameId,
    [Required][property: JsonPropertyName("userid")] Guid UserId
 );

public record FriendsListItemReturnModel(
    [Required] Guid userId,
    [Required] string DisplayName,
    [Required] bool IsOnline
 );