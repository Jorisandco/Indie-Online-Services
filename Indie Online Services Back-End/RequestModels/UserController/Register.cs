using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels.UserController;

public record RegisterRequestModel(
    [property: JsonPropertyName("gameid")][FromRoute] string GameId,
    [property: JsonPropertyName("displayname")][Required][StringLength(25, MinimumLength = 4)] string DisplayName,
    [property: JsonPropertyName("password")][Required][StringLength(40, MinimumLength = 4)] string Password,
    [property: JsonPropertyName("passwordcheck")][Required][StringLength(40, MinimumLength = 4)] string PasswordCheck
 );

public record RegisterReturnModel(
    [Required] Guid UserId,
    [Required] string DisplayName
 );