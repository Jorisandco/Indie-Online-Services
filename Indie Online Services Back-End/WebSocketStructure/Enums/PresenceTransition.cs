namespace Indie_Online_Services_Back_End.WebSocketStructure.Enums
{
    public enum PresenceTransition
    {
        None,
        WentOnline,  // Active socket count for user went 0 -> 1
        WentOffline  // Active socket count for user went 1 -> 0
    }
}
