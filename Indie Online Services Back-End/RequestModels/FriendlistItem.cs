using System.ComponentModel.DataAnnotations;

namespace Indie_Online_Services_Back_End.RequestModel;

public record FriendsListItem(
    [Required] Guid Playerid,
    [Required] string DisplayName,
    [Required] bool IsOnline
 );