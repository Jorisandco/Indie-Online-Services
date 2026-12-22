using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record IsUserLoggedInRequestModel(
    [Required][property: JsonPropertyName("gameid")] string GameId,
    [Required][property: JsonPropertyName("userid")] Guid UserId
 );

public record IsUserLoggedInReturnModel(
    [Required] Guid UserID,
    string DisplayName
 );