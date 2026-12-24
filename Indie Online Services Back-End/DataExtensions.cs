using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC;
using System.Reflection;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.EntityFrameworkCore;
using Indie_Online_Services_Back_End.DatabaseModels;

namespace Indie_Online_Services_Back_End
{
    public static class DataExtensions
    {
        public static void MigrateDb(this WebApplication app)
        {
            using IServiceScope scope = app.Services.CreateScope();
            IndieOnlineServicesContext context = scope.ServiceProvider.GetRequiredService<IndieOnlineServicesContext>();
            context.Database.Migrate();
        }

        public static void CreateRPCMethodObject(this WebApplication app)
        {
            RpcMethods rpcMethods = app.Services.GetRequiredService<RpcMethods>();
        }

        public static void CreateWebSocketClassObject(this WebApplication app)
        {
            WebsocketClass WebClass = app.Services.GetRequiredService<WebsocketClass>();
        }

        public static async void CreateSettingloaderObject(this WebApplication app)
        {
            SettingsLoader settingsLoader = app.Services.GetRequiredService<SettingsLoader>();

            bool loaded = await settingsLoader.InitializeAsync();
            if (!loaded)
            {
                app.Logger.LogWarning("Application started without valid game settings loaded.");
            }
        }

        public static void LoadGameSettings(this WebApplicationBuilder builder)
        {
            builder.Services.AddSingleton(b =>
            {
                ILogger<SettingsLoader> logger = b.GetRequiredService<ILogger<SettingsLoader>>();
                IHostEnvironment env = b.GetRequiredService<IHostEnvironment>();
                string fileLocation = Path.Combine(env.ContentRootPath, "config", "Game_configuration_settings.json");

                return new SettingsLoader(fileLocation, logger);
            });
        }

        public static void CreateRPCMethods(this WebApplicationBuilder builder)
        {
            Assembly[] assemblies = [Assembly.GetExecutingAssembly()];

            List<RpcHandlerDescriptor> descriptors = assemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IRPCHandler)))
                .SelectMany(t => t.GetCustomAttributes<RpcMethodAttribute>(inherit: false)
                    .Select(attr => new RpcHandlerDescriptor(attr.Name, t)))
                .ToList();

            foreach (Type handlerType in descriptors.Select(d => d.HandlerType).Distinct())
            {
                builder.Services.AddScoped(handlerType);
            }

            builder.Services.AddSingleton<IEnumerable<RpcHandlerDescriptor>>(descriptors);
            builder.Services.AddSingleton<RpcMethods>();
        }

        public static void CreateWebSocketClass(this WebApplicationBuilder builder)
        {
            builder.Services.AddSingleton(b =>
            {
                ILogger<WebsocketClass> logger = b.GetRequiredService<ILogger<WebsocketClass>>();
                return new WebsocketClass(logger);
            });
        }

        // for now keep this as a comment we will use it later 
        //public static void CreatePartyObject(this WebApplicationBuilder builder)
        //{
        //    builder.Services.AddSingleton(b =>
        //    {
        //        ILogger<PartyHandler> logger = b.GetRequiredService<ILogger<PartyHandler>>();
        //        WebsocketClass webclass = b.GetRequiredService<WebsocketClass>();
        //        IndieOnlineServicesContext dbFactory = b.GetRequiredService<IndieOnlineServicesContext>();

        //        return new PartyHandler(webclass, logger, dbFactory);
        //    });
        //}

        public static void CreateDatabase(this WebApplicationBuilder builder)
        {
            string connectionString = DatabaseConnectionStringCreator.GetDatabaseConnetionString();
            bool isDevelopment = builder.Environment.IsDevelopment();

            builder.Services.AddPooledDbContextFactory<IndieOnlineServicesContext>(opt =>
                opt.UseNpgsql(connectionString).UseSeeding((context, _) =>
                {
                    if (!isDevelopment)
                    {
                        return;
                    }

                    var db = (IndieOnlineServicesContext)context;
                    if (!db.users.Any())
                    {
                        List<Users> testUsers =
                        [
                            new() { user_id = Guid.NewGuid(), display_name = "JorisandCo", is_online = false, password = Encryption.HandlePasswordEncryp("test") },
                            new() { user_id = Guid.NewGuid(), display_name = "Morgumeow", is_online = false, password = Encryption.HandlePasswordEncryp("test12") },
                            new() { user_id = Guid.NewGuid(), display_name = "Hank", is_online = false, password = Encryption.HandlePasswordEncryp("TeSt_90") }
                        ];

                        List<Friends> testFriends =
                        [
                            new() { RequesterId = testUsers[1].user_id, AddresseeId = testUsers[2].user_id, Status = FriendshipStatus.pending },
                            new() { RequesterId = testUsers[0].user_id, AddresseeId = testUsers[1].user_id, Status = FriendshipStatus.accepted },
                            new() { RequesterId = testUsers[0].user_id, AddresseeId = testUsers[2].user_id, Status = FriendshipStatus.Blocked }
                        ];

                        db.users.AddRange(testUsers);
                        db.friends.AddRange(testFriends);
                        db.SaveChanges();
                    }
                })
            );

            builder.Services.AddScoped(sp =>
                sp.GetRequiredService<IDbContextFactory<IndieOnlineServicesContext>>().CreateDbContext());
        }
    }
}