using Indie_Online_Services_Back_End.Database;
using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.Settings;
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
                                    new Users() { user_id= Guid.NewGuid(), display_name = "JorisandCo", is_online = false },
                                new Users() { user_id= Guid.NewGuid(), display_name = "Morgumeow", is_online = false },
                                new Users() { user_id= Guid.NewGuid(), display_name = "Hank", is_online = false }
                             ];

                            List<Friends> Testfriends = [
                                    new Friends() {RequesterId = TestUsers[1].user_id, AddresseeId = TestUsers[2].user_id, Status = FriendshipStatus.pending },
                                new Friends() {RequesterId = TestUsers[0].user_id, AddresseeId = TestUsers[2].user_id, Status = FriendshipStatus.Blocked },
                                new Friends() {RequesterId = TestUsers[0].user_id, AddresseeId = TestUsers[1].user_id, Status = FriendshipStatus.accepted },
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
