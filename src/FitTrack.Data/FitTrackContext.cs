using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Data;

public enum AppMode { Standard, Demo }

public sealed class FitTrackContext(DbContextOptions<FitTrackContext> options) : DbContext(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<Activity> Activities => Set<Activity>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Profile>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<Activity>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<Activity>().HasOne(x => x.Profile).WithMany(x => x.Activities)
            .HasForeignKey(x => x.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}
