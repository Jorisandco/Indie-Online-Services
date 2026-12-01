using Indie_Online_Services_Back_End.Settings;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Indie_Online_Services_Back_End.Classes
{
    public class SettingsLoader
    {
        private static readonly JsonSerializerOptions jsonSerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            WriteIndented = true,
        };

        private readonly string _filePath;
        private readonly ILogger<SettingsLoader> _logger;
        private readonly SemaphoreSlim _lock = new(1, 1);

        private int _version = 1;
        private ConcurrentDictionary<string, GameSpecificSettings> _games= new ConcurrentDictionary<string, GameSpecificSettings>();

        public SettingsLoader(string filePath, ILogger<SettingsLoader> logger)
        {
            _filePath = filePath;
            _logger = logger;
        }

        public bool TryGetGameSettings(string gameid, [NotNullWhen(true)] out GameSpecificSettings? gameSettings)
        {
            if (!string.IsNullOrWhiteSpace(gameid) &&
                _games.TryGetValue(gameid, out GameSpecificSettings? found) && 
                found.Enabled) 
            {
                gameSettings = found;
                return true;
            }

            gameSettings = null;
            return false;
        }

        public IReadOnlyDictionary<string, GameSpecificSettings> GetAllGames() => _games;

        private async Task<bool> LoadSettingsAsync(CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                if (!File.Exists(_filePath))
                {
                    _logger.LogError("Game settings file not found at {FilePath}", _filePath);
                    return false;
                }

                string json = await File.ReadAllTextAsync(_filePath, cancellationToken);
                GameSettingsRoot? root = JsonSerializer.Deserialize<GameSettingsRoot>(json, jsonSerializerOptions);

                if (root is null || root.Games.Count == 0)
                {
                    _logger.LogError("Game settings file {FilePath} is empty or invalid", _filePath);
                    return false;
                }

                var loadedGames = new ConcurrentDictionary<string, GameSpecificSettings>(StringComparer.OrdinalIgnoreCase);

                foreach (var (gameId, game) in root.Games)
                {
                    if (string.IsNullOrWhiteSpace(gameId))
                    {
                        _logger.LogWarning("Skipping game entry with blank Game_ID");
                        continue;
                    }

                    game.GameId = gameId;
                    ResolveConflictsAndValidate(game);
                    loadedGames[gameId] = game;
                }

                _version = root.Version;
                _games = loadedGames;

                _logger.LogInformation("Loaded {Count} game setting profiles (Version {Version})", _games.Count, _version);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load game settings from {FilePath}", _filePath);
                return false;
            }
            finally
            {
                _lock.Release();
            }
        }

        private void ResolveConflictsAndValidate(GameSpecificSettings game)
        {
            // 1. Friends dependency: PartySystem and FriendSessionInvites require Friends enabled
            if (!game.Friends.Enabled)
            {
                if (game.PartySystem.Enabled)
                {
                    game.PartySystem.Enabled = false;
                    _logger.LogWarning("[{GameId}] PartySystem disabled because Friends is disabled", game.GameId);
                }

                if (game.Sessions.FriendSessionInvitesEnabled)
                {
                    game.Sessions.FriendSessionInvitesEnabled = false;
                    _logger.LogWarning("[{GameId}] FriendSessionInvitesEnabled disabled because Friends is disabled", game.GameId);
                }
            }

            // 2. If PartySystem is disabled, clear per-gamemode party limit overrides
            if (!game.PartySystem.Enabled)
            {
                foreach (var mode in game.Gamemodes.Modes)
                {
                    if (mode.GamemodePartyLimit.HasValue)
                    {
                        mode.GamemodePartyLimit = null;
                        _logger.LogWarning(
                            "[{GameId}] Cleared GamemodePartyLimit on mode '{ModeName}' because PartySystem is disabled",
                            game.GameId,
                            mode.Name);
                    }
                }
            }

            // 3. Ensure unique gamemode names per game (case-insensitive)
            var seenModes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var uniqueModes = new List<GamemodeDefinition>();
            foreach (var mode in game.Gamemodes.Modes)
            {
                if (string.IsNullOrWhiteSpace(mode.Name))
                {
                    _logger.LogWarning("[{GameId}] Skipping gamemode with empty Name", game.GameId);
                    continue;
                }

                if (!seenModes.Add(mode.Name))
                {
                    _logger.LogWarning("[{GameId}] Duplicate gamemode Name '{ModeName}' ignored", game.GameId, mode.Name);
                    continue;
                }

                uniqueModes.Add(mode);
            }
            game.Gamemodes.Modes = uniqueModes;

            // 4. Normalize chat channels
            if (game.Gamechat.Enabled && !game.Gamechat.ChannelsEnabled)
            {
                game.Gamechat.AllowedChannels = new List<string> { "all" };
            }
        }

        public Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
            => LoadSettingsAsync(cancellationToken);

        public Task<bool> ReloadAsync(CancellationToken cancellationToken = default)
            => LoadSettingsAsync(cancellationToken);
    }
}
