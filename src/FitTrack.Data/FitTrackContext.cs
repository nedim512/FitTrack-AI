using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Data;

public enum AppMode { Standard, Demo }

public sealed class FitTrackContext(DbContextOptions<FitTrackContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Package> Packages => Set<Package>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Member>().Property(x => x.FullName).HasMaxLength(120).IsRequired();
        model.Entity<Member>().Property(x => x.Phone).HasMaxLength(30);
        model.Entity<Package>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<Package>().Property(x => x.Price).HasPrecision(12, 2);
        model.Entity<Membership>().Property(x => x.Fee).HasPrecision(12, 2);
        model.Entity<Payment>().Property(x => x.Amount).HasPrecision(12, 2);
        model.Entity<Membership>().HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Membership>().HasOne(x => x.Package).WithMany().HasForeignKey(x => x.PackageId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Payment>().HasOne(x => x.Membership).WithMany().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Visit>().HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Visit>().HasOne(x => x.Membership).WithMany().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Visit>().HasIndex(x => x.MemberId).IsUnique().HasFilter("\"ExitedAt\" IS NULL");
    }
}
