using System.Text.Json;
using Npgsql;

namespace Indie_Online_Services_Back_End.Settings
{
    public class DatabaseConnectionStringCreator
    {
        public static string GetDatabaseConnetionString()
        {
            DatabaseConnectionInfo? ConnectionInfo = null;
            NpgsqlConnection? connection;

            string configPath = Path.Combine(AppContext.BaseDirectory, "config", "config.json");

            if (!File.Exists(configPath))

                throw new FileNotFoundException("Database config file not found.", configPath);

            string json = File.ReadAllText(configPath);
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("Config file is empty.");
            }

            ConnectionInfo = JsonSerializer.Deserialize<DatabaseConnectionInfo>(json);

            NpgsqlConnectionStringBuilder builder = new()
            {
                Host = ConnectionInfo.Value.Host,
                Port = ConnectionInfo.Value.Port,
                Username = ConnectionInfo.Value.Username,
                Password = ConnectionInfo.Value.Password,
                Database = ConnectionInfo.Value.Database
            };

            return builder.ConnectionString;
        }
    }
}