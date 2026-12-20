using Indie_Online_Services_Back_End.Classes;
using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC;
using System.Reflection;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Indie_Online_Services_Back_End.Settings;
using Indie_Online_Services_Back_End.WebSocketStructure;
using Microsoft.EntityFrameworkCore;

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

        public static async void CreateSettingloaderObject(this WebApplication app)
        {
            SettingsLoader settingsLoader = app.Services.GetRequiredService<SettingsLoader>();

            bool loaded = await settingsLoader.InitializeAsync();
            if (!loaded)
            {
                app.Logger.LogWarning("Application started without valid game settings loaded.");
            }
        }

        public static void CreateWebSocketClassObject(this WebApplication app)
        {
            WebsocketClass webclass = app.Services.GetRequiredService<WebsocketClass>();
        }

        public static void LoadGameSettings(this WebApplicationBuilder builder)
        {
            builder.Services.AddSingleton(b =>
            {
                ILogger<SettingsLoader> logger = b.GetRequiredService<ILogger<SettingsLoader>>();
                IHostEnvironment env = b.GetRequiredService<IHostEnvironment>();
                string fileLocation = env.ContentRootPath + "/config/Game_configuration_settings.json";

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
            builder.Services.AddSingleton(b => {
                ILogger<WebsocketClass> logger = b.GetRequiredService<ILogger<WebsocketClass>>();

                return new WebsocketClass(logger);
            });
        }

        public static void CreateDatabase(this WebApplicationBuilder builder)
        {
            builder.Services.AddDbContextPool<IndieOnlineServicesContext>(opt =>
            opt.UseNpgsql(DatabaseConnectionStringCreator.GetDatabaseConnetionString()).UseSeeding((context, _) =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        var db = (IndieOnlineServicesContext)context;

                        if (!db.users.Any())
                        {
                            List<Users> TestUsers = [
                                new Users() { user_id= Guid.NewGuid(), display_name = "JorisandCo", is_online = false, password = Encryption.HandlePasswordEncryp("test") },
                                new Users() { user_id= Guid.NewGuid(), display_name = "Morgumeow", is_online = false, password = Encryption.HandlePasswordEncryp("test12") },
                                new Users() { user_id= Guid.NewGuid(), display_name = "Hank", is_online = false, password = Encryption.HandlePasswordEncryp("TeSt_90") }
                             ];

                            List<Friends> Testfriends = [
                               new Friends() {RequesterId = TestUsers[1].user_id, AddresseeId = TestUsers[2].user_id, Status = FriendshipStatus.pending },
                                new Friends() {RequesterId = TestUsers[0].user_id, AddresseeId = TestUsers[1].user_id, Status = FriendshipStatus.accepted },
                                new Friends() {RequesterId = TestUsers[0].user_id, AddresseeId = TestUsers[2].user_id, Status = FriendshipStatus.Blocked },
                         ];


                            db.users.AddRange(TestUsers);
                            db.friends.AddRange(Testfriends);

                            db.SaveChanges();
                        }
                    }
                })
            );
        }
    }
}
