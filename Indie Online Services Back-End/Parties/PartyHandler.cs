using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.Parties.enums;
using Indie_Online_Services_Back_End.Parties.structures;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Parties
{
    public class PartyHandler(WebsocketClass webclass, ILogger<PartyHandler> _logger, IndieOnlineServicesContext context)
    {
        private readonly List<PartyStructure> Parties = new List<PartyStructure>();
        private readonly object _lock = new object();

        public async Task<bool> JoinParty(Guid userId, Guid partyId)
        {
            bool doesUserExist = await context.users.AnyAsync(u => u.user_id == userId);
            if (!doesUserExist)
            {
                _logger.LogWarning("User {UserId} does not exist", userId);
                return false;
            }

            lock (_lock)
            {
                PartyStructure? party = Parties.Find(p => p.PartyId == partyId);
                if (party is null)
                {
                    _logger.LogWarning("Party {PartyId} does not exist", partyId);
                    return false;
                }

                PartyMember? existingMember = party.Members.Find(m => m.UserId == userId);

                if (party.State == PartyState.closed)
                {
                    if (existingMember is null)
                    {
                        _logger.LogWarning("User {UserId} is not invited to closed party {PartyId}", userId, partyId);
                        return false;
                    }

                    if (existingMember.Role != PartyMemberRole.invited)
                    {
                        _logger.LogWarning(
                            "User {UserId} cannot join closed party {PartyId} from role {CurrentRole}",
                            userId,
                            partyId,
                            existingMember.Role);
                        return false;
                    }

                    existingMember.Role = PartyMemberRole.Member;
                    return true;
                }

                // Open party: promote existing invite if present, or block if already active
                if (existingMember is not null)
                {
                    if (existingMember.Role == PartyMemberRole.invited)
                    {
                        existingMember.Role = PartyMemberRole.Member;
                        return true;
                    }

                    _logger.LogWarning(
                        "User {UserId} is already in party {PartyId} with role {CurrentRole}",
                        userId,
                        partyId,
                        existingMember.Role);
                    return false;
                }

                party.Members.Add(new PartyMember
                {
                    UserId = userId,
                    Role = PartyMemberRole.Member
                });
                return true;
            }
        }

        public async Task<bool> LeaveParty(Guid UserId, Guid PartyId)
        {
            bool doesUserExist = await context.users.AnyAsync(u => u.user_id == UserId);
            if (!doesUserExist)
            {
                _logger.LogWarning("User {UserId} does not exist", UserId);
                return false;
            }

            lock (_lock)
            {
                PartyStructure? party = Parties.Find(p => p.PartyId == PartyId);
                if (party is null)
                {
                    _logger.LogWarning("Party {PartyId} does not exist", PartyId);
                    return false;
                }

                PartyMember? member = party.Members.Find(m => m.UserId == UserId);
                if (member is null)
                {
                    _logger.LogWarning("User {UserId} is not in party {PartyId}", UserId, PartyId);
                    return false;
                }

                bool removed = party.Members.Remove(member);
                if (!removed)
                {
                    return false;
                }

                if (party.Members.Count == 0)
                {
                    Parties.Remove(party);
                    return true;
                }

                if (party.LeaderId == UserId || member.Role == PartyMemberRole.Leader)
                {
                    PartyMember nextLeader = party.Members[0];
                    nextLeader.Role = PartyMemberRole.Leader;
                    party.LeaderId = nextLeader.UserId;
                }

                return true;
            }
        }

        public async Task<bool> SendPartyInvite(Guid inviterId, Guid invitedId, Guid? partyId)
        {
            if (inviterId == invitedId)
            {
                _logger.LogWarning("User {UserId} attempted to invite themselves to a party", inviterId);
                return false;
            }

            bool inviterExists = await context.users.AnyAsync(u => u.user_id == inviterId);
            if (!inviterExists)
            {
                _logger.LogWarning("Inviter {InviterId} does not exist", inviterId);
                return false;
            }

            bool invitedExists = await context.users.AnyAsync(u => u.user_id == invitedId);
            if (!invitedExists)
            {
                _logger.LogWarning("Invited user {InvitedId} does not exist", invitedId);
                return false;
            }

            if (partyId is null)
            {
                if (await CreateParty(inviterId, invitedId))
                {
                    return true;
                }

                _logger.LogWarning("Failed to create party for inviter {InviterId} and invited {InvitedId}", inviterId, invitedId);
                return false;
            }

            lock (_lock)
            {
                PartyStructure? party = Parties.Find(p => p.PartyId == partyId.Value);
                if (party is null)
                {
                    _logger.LogWarning("Party {PartyId} not found", partyId.Value);
                    return false;
                }

                // Optional: ensure inviter is actually in the party
                bool inviterInParty = party.Members.Any(m => m.UserId == inviterId);
                if (!inviterInParty)
                {
                    _logger.LogWarning("User {InviterId} is not in party {PartyId}", inviterId, partyId.Value);
                    return false;
                }

                // Prevent duplicate members/invites
                if (party.Members.Any(m => m.UserId == invitedId))
                {
                    _logger.LogWarning("User {InvitedId} is already in or invited to party {PartyId}", invitedId, partyId.Value);
                    return false;
                }

                party.Members.Add(new PartyMember
                {
                    UserId = invitedId,
                    Role = PartyMemberRole.invited
                });

                return true;
            }
        }

        // this function just denies it 
        public async Task<bool> DenyPartyInvite(Guid userId, Guid partyId)
        {
            bool doesUserExist = await context.users.AnyAsync(u => u.user_id == userId);
            if (!doesUserExist)
            {
                _logger.LogWarning("User {UserId} does not exist", userId);
                return false;
            }

            lock (_lock)
            {
                PartyStructure? party = Parties.Find(p => p.PartyId == partyId);
                if (party is null)
                {
                    _logger.LogWarning("Party {PartyId} does not exist", partyId);
                    return false;
                }

                PartyMember? member = party.Members.Find(m => m.UserId == userId);
                if (member is null)
                {
                    _logger.LogWarning("User {UserId} has no pending invite for party {PartyId}", userId, partyId);
                    return false;
                }

                if (member.Role != PartyMemberRole.invited)
                {
                    _logger.LogWarning(
                        "User {UserId} cannot deny invite for party {PartyId} from role {CurrentRole}",
                        userId,
                        partyId,
                        member.Role);
                    return false;
                }

                party.Members.Remove(member);
                return true;
            }
        }

        // when a party doesn't exist yet and you invite someone and they join call this to create it 
        // this function should also hand the creators party id to their websocket connection model
        // and set the creator to leader
        public async Task<bool> CreateParty(Guid leaderId, Guid Member)
        {
            bool doesUserExist = await context.users.AnyAsync(u => u.user_id == leaderId);

            if (leaderId == Guid.Empty || !doesUserExist)
            {
                _logger.LogWarning($"Party Leader doesn't exist userID {leaderId}");
                return false;
            }

            Guid PartyId = Guid.NewGuid();
            PartyState state = PartyState.closed;

            List<PartyMember> partyMembers = new List<PartyMember>();
            partyMembers.Add(new PartyMember { UserId = leaderId, Role = PartyMemberRole.Leader }); // add leader
            partyMembers.Add(new PartyMember { UserId = Member, Role = PartyMemberRole.invited }); // add first member

            PartyStructure newParty = new PartyStructure { PartyId = PartyId, State = state, LeaderId = leaderId, Members = partyMembers };

            lock (_lock)
            {
                Parties.Add(newParty);
            }

            return true;
        }

        // Sets the party leader
        public async Task<bool> SetPartyLeader(Guid currentLeaderId, Guid newLeaderId, Guid partyId)
        {
            bool currentLeaderExists = await context.users.AnyAsync(u => u.user_id == currentLeaderId);
            if (!currentLeaderExists)
            {
                _logger.LogWarning("Current leader {CurrentLeaderId} does not exist", currentLeaderId);
                return false;
            }

            bool newLeaderExists = await context.users.AnyAsync(u => u.user_id == newLeaderId);
            if (!newLeaderExists)
            {
                _logger.LogWarning("New leader {NewLeaderId} does not exist", newLeaderId);
                return false;
            }

            lock (_lock)
            {
                PartyStructure? party = Parties.Find(p => p.PartyId == partyId);
                if (party is null)
                {
                    _logger.LogWarning("Party {PartyId} not found", partyId);
                    return false;
                }

                PartyMember? currentLeader = party!.Members.Find(m => m.UserId == currentLeaderId);
                PartyMember? newLeader = party!.Members.Find(m => m.UserId == newLeaderId);

                if (currentLeader is null || newLeader is null)
                {
                    _logger.LogWarning(
                        "One or both users ({CurrentLeaderId}, {NewLeaderId}) are not in party {PartyId}",
                        currentLeaderId,
                        newLeaderId,
                        partyId);
                    return false;
                }

                if (party.LeaderId != currentLeaderId || currentLeader.Role != PartyMemberRole.Leader)
                {
                    _logger.LogWarning(
                        "User {CurrentLeaderId} is not the current leader of party {PartyId}",
                        currentLeaderId,
                        partyId);
                    return false;
                }

                if (currentLeaderId == newLeaderId)
                {
                    party.LeaderId = newLeaderId;
                    newLeader.Role = PartyMemberRole.Leader;
                    return true;
                }

                currentLeader.Role = PartyMemberRole.Member;
                newLeader.Role = PartyMemberRole.Leader;
                party.LeaderId = newLeaderId;
                return true;
            }
        }
    }
}
