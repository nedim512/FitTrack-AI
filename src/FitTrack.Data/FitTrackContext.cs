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

public sealed class ActivityService(AppMode mode)
{
    public FitTrackContext Open()
    {
        var variable = mode == AppMode.Demo ? "FITTRACK_DEMO_CONNECTION" : "FITTRACK_STANDARD_CONNECTION";
        var connection = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException($"{variable} ortam değişkenini yapılandırın.");
        var parsed = new Npgsql.NpgsqlConnectionStringBuilder(connection);
        var expected = mode == AppMode.Demo ? "fittrack_demo" : "fittrack_standard";
        if (parsed.Database != expected)
            throw new InvalidOperationException($"Bu mod için veritabanı adı {expected} olmalıdır.");
        return new FitTrackContext(new DbContextOptionsBuilder<FitTrackContext>().UseNpgsql(connection).Options);
    }

    public async Task InitializeAsync()
    {
        await using var db = Open();
        await db.Database.EnsureCreatedAsync();
        if (mode != AppMode.Demo || await db.Profiles.AnyAsync()) return;
        var profile = new Profile { Name = "Demo Kullanıcı (Sentetik)" };
        for (int i = 0; i < 14; i++)
            profile.Activities.Add(new Activity { Name = i % 2 == 0 ? "Yürüyüş" : "Bisiklet", Minutes = 20 + i * 2, Date = DateOnly.FromDateTime(DateTime.Today.AddDays(-i)) });
        db.Profiles.Add(profile);
        await db.SaveChangesAsync();
    }

    public async Task<List<Activity>> ListAsync()
    {
        await using var db = Open();
        return await db.Activities.AsNoTracking().OrderByDescending(x => x.Date).ToListAsync();
    }

    public async Task SaveAsync(int id, string name, int minutes)
    {
        await using var db = Open();
        var item = id == 0 ? new Activity() : await db.Activities.SingleAsync(x => x.Id == id);
        item.Name = name.Trim();
        item.Minutes = minutes;
        item.Validate();
        if (id == 0)
        {
            var profile = await db.Profiles.FirstOrDefaultAsync();
            if (profile is null) { profile = new Profile { Name = "Kullanıcı" }; db.Profiles.Add(profile); }
            item.Profile = profile;
            db.Activities.Add(item);
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = Open();
        await db.Activities.Where(x => x.Id == id).ExecuteDeleteAsync();
    }
}
