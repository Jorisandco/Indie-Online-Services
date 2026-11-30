using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Indie_Online_Services_Back_End.Models
{
    public class Users
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public Guid user_id { get; set; }
        public required string display_name { get; set; }
        public required bool is_online { get; set; }

        public ICollection<Friends> SentFriendRequests { get; set; } = new List<Friends>();
        public ICollection<Friends> ReceivedFriendRequests { get; set; } = new List<Friends>();
    }
}