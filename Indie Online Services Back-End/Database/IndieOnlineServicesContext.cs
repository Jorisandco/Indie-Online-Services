using Indie_Online_Services_Back_End.Models;
using Indie_Online_Services_Back_End.Settings;
using Microsoft.EntityFrameworkCore;

namespace Indie_Online_Services_Back_End.Database
{
    public class IndieOnlineServicesContext(DbContextOptions<IndieOnlineServicesContext> options) : DbContext(options)
    {
        public DbSet<users> users {  get; set; }
    }
}
