using Indie_Online_Services_Back_End.PartyStructure.enums;

namespace Indie_Online_Services_Back_End.PartyStructure.structures
{
    public class PartyMember
    {
        Guid UserId { get; set; }
        PartyMemberRole Role {  get; set; }
    }
}
