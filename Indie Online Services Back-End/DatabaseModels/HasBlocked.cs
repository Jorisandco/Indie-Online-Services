using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Indie_Online_Services_Back_End.DatabaseModels
{
    public class HasBlocked
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public Guid BlockedId { get; set; }
        public Users Blocked { get; set; } = null!;
    }
}