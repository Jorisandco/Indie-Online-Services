using Indie_Online_Services_Back_End.DatabaseModels;
using Indie_Online_Services_Back_End.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Indie_Online_Services_Back_End.Database
{
    public class IndieOnlineServicesContext(DbContextOptions<IndieOnlineServicesContext> options) : DbContext(options)
    {
        public DbSet<Users> users {  get; set; }
        public DbSet<Friends> friends { get; set; }
        public DbSet<HasBlocked> has_blocked { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Users>(e =>
            {
                e.HasIndex(u => u.display_name)
                    .IsUnique();
            });

            modelBuilder.Entity<HasBlocked>(e =>
            {
                e.HasKey(HB => new { HB.UserId, HB.BlockedId });

                e.HasOne(HB => HB.User)
                .WithMany(HB => HB.BlockedUsers)
                .HasForeignKey(HB => HB.UserId)
                .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(HB => HB.Blocked)
                .WithMany(HB => HB.BlockedByUsers)
                .HasForeignKey(HB => HB.BlockedId)
                .OnDelete(DeleteBehavior.Cascade);

                e.ToTable(t => t.HasCheckConstraint(
                    "CK_Blocked_NotSelf",
                    "\"BlockedId\" <> \"UserId\""));

                e.HasIndex(f => new { f.BlockedId, f.UserId });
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
