using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Indie_Online_Services_Back_End.DatabaseModels
{
    public enum FriendshipStatus
    {
        pending = 0,
        accepted = 1,
        Blocked = 2,
    }

    public class Friends
    {
        public Guid RequesterId { get; set; }
        public Users Requester { get; set; } = null!;

        public Guid AddresseeId { get; set; }
        public Users Addressee { get; set; } = null!;

        public FriendshipStatus Status { get; set; } = FriendshipStatus.pending;
    }
}
