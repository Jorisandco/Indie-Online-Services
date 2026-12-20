namespace Indie_Online_Services_Back_End.WebSocketStructure.Enums
{
    public enum MessageFunction
    {
        // N: Notification
        // C: Chat
        // E Event like changing gamemode or something 
        C_Message = 0, // used for chat messages
        N_ChatNotification = 1,
        N_FriendRequest = 2,
        N_PartyInvite = 3,
        N_Offline = 4,
        N_Online = 5,
    }
}
