using Indie_Online_Services_Back_End.Parties.enums;

namespace Indie_Online_Services_Back_End.Parties.structures
{
    public class PartyStructure
    {
        public required Guid PartyId { get; set; }
        public required Guid LeaderId { get; set; }
        public PartyState State { get; set; } = PartyState.closed;
        public required List<PartyMember>? Members { get; set; }
    }
}
