using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Indie_Online_Services_Back_End.Database
{
    public class IndieOnlineServicesContext(DbContextOptions<IndieOnlineServicesContext> options) : DbContext(options)
    {
        public DbSet<Users> users {  get; set; }
        public DbSet<Friends> friends { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Users>(e =>
            {
                e.HasIndex(u => u.display_name)
                    .IsUnique();
            });

            modelBuilder.Entity<Friends>(e =>
            {
                e.HasKey(f => new { f.RequesterId, f.AddresseeId });

                e.HasOne(f => f.Requester)
                .WithMany(u => u.SentFriendRequests)
                .HasForeignKey(f => f.RequesterId)
                .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(f => f.Addressee)
                    .WithMany(u => u.ReceivedFriendRequests)
                    .HasForeignKey(f => f.AddresseeId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.ToTable(t => t.HasCheckConstraint(
                    "CK_Friendship_NotSelf",
                    "\"RequesterId\" <> \"AddresseeId\""));

                e.HasIndex(f => new { f.AddresseeId, f.Status });
            });
        }
    }
}
