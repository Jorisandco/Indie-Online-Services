using Indie_Online_Services_Back_End.Parties.enums;

namespace Indie_Online_Services_Back_End.Parties.structures
{
    public struct PartyStructure
    {
        public Guid PartyId { get; set; }
        public Guid LeaderId { get; set; }
        public PartyState State { get; set; }
        public List<PartyMember> Members { get; set; }
    }
}
