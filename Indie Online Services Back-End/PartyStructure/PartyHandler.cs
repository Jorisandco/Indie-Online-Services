using Indie_Online_Services_Back_End.WebSocketStructure;

namespace Indie_Online_Services_Back_End.PartyStructure
{
    public class PartyHandler(WebsocketClass webclass, ILogger<PartyHandler> _logger, IndieWebsocketContext context)
    {
        public async Task<bool> JoinParty()
        {

        }

        public async Task<bool> LeaveParty()
        {

        }

        public async Task<bool> DenyPartyInvite()
        {

        }

        // when a party doesn't exist yet and you invite someone and they join call this to create it 
        // this function should also hand the creators party id to their websocket connection model
        // and set the creator to leader
        public async Task<bool> CreateParty()
        {

        }

        // sets the party leader
        public async Task<bool> SetPartyLeader()
        {

        }
    }
}
