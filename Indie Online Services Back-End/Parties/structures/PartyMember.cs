using Indie_Online_Services_Back_End.Parties.enums;

namespace Indie_Online_Services_Back_End.Parties.structures
{
    public class PartyMember
    {
        public Guid UserId { get; set; }
        public PartyMemberRole Role {  get; set; }
    }
}
