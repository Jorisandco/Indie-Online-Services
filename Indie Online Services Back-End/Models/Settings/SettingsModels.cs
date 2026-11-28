namespace Indie_Online_Services_Back_End.Models.Settings
{
    public sealed class GameSettingsRoot
    {
        public int Version { get; set; } = 1;
        public Dictionary<string, GameSpecificSettings> Games { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class GameSpecificSettings
    {
        public string GameId { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
        public NetworkingSettings Networking { get; set; } = new();
        public FriendsSettings Friends { get; set; } = new();
        public SessionSettings Sessions { get; set; } = new();
        public PartySystemSettings PartySystem { get; set; } = new();
        public GamechatSettings Gamechat { get; set; } = new();
        public GamemodeSettings Gamemodes { get; set; } = new();
    }

    public sealed class NetworkingSettings
    {
        public int MaxPlayersPerSession { get; set; } = 10;
        public bool AllowRelayFallback { get; set; } = true;
        public int MaxWebSocketMessageBytes { get; set; } = 4096;
    }

    public sealed class FriendsSettings
    {
        public bool Enabled { get; set; } = false;
    }

    public sealed class SessionSettings
    {
        public bool SessionBrowserEnabled { get; set; } = false;
        public bool FriendSessionInvitesEnabled { get; set; } = false;
    }

    public sealed class PartySystemSettings
    {
        public bool Enabled { get; set; } = false;
        public int PartySystemLimit { get; set; } = 5;
    }

    public sealed class GamechatSettings
    {
        public bool Enabled { get; set; } = false;
        public bool ChannelsEnabled { get; set; } = false;
        public List<string> AllowedChannels { get; set; } = new() { "all" };
    }

    public sealed class GamemodeSettings
    {
        public bool Enabled { get; set; } = false;
        public List<GamemodeDefinition> Modes { get; set; } = new();
    }

    public sealed class GamemodeDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Maps { get; set; } = new();
        public int? GamemodePartyLimit { get; set; }
    }
}
