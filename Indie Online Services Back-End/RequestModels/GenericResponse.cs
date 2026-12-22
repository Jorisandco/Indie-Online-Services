using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels
{
    public sealed record GenericResponse
    (
        [Required][property: JsonPropertyName("message")] string Message,
        [Required][property: JsonPropertyName("success")] bool Success
    );
}
