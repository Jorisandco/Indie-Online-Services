using Indie_Online_Services_Back_End.PartyStructure.enums;

namespace Indie_Online_Services_Back_End.PartyStructure.structures
{
    public struct PartyStructure
    {
        Guid PartyId { get; set; }
        Guid LeaderId { get; set; }
        PartyState State { get; set; }
        PartyMember[] Members { get; set; }
    }
}
