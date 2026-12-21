using Indie_Online_Services_Back_End.Parties.enums;

namespace Indie_Online_Services_Back_End.Parties.structures
{
    public class PartyMember
    {
        public required Guid UserId { get; set; }
        public PartyMemberRole Role { get; set; } = PartyMemberRole.Member;
    }
}
