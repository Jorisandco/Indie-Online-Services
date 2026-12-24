using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Indie_Online_Services_Back_End.DatabaseModels
{
    public class Users
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public Guid user_id { get; set; }
        public required string display_name { get; set; }
        [NotNull] public required string password { get; set; }
        public required bool is_online { get; set; } = false;

        public ICollection<Friends> SentFriendRequests { get; set; } = new List<Friends>();
        public ICollection<Friends> ReceivedFriendRequests { get; set; } = new List<Friends>();
        public ICollection<HasBlocked> BlockedByUsers { get; set; } = new List<HasBlocked>();
        public ICollection<HasBlocked> BlockedUsers { get; set; } = new List<HasBlocked>();
    }
}