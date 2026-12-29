using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Data;

public sealed class ActivityService(AppMode mode) : IActivityHistory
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
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Serialize first-run profile creation across application processes.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(71924001)");
        if (mode != AppMode.Demo || await db.Profiles.AnyAsync()) return;
        var profile = new Profile { Name = "Demo Kullanıcı (Sentetik)" };
        for (int i = 0; i < 14; i++)
            profile.Activities.Add(new Activity { Name = i % 2 == 0 ? "Yürüyüş" : "Bisiklet", Minutes = 20 + i * 2, Date = DateOnly.FromDateTime(DateTime.Today.AddDays(-i)) });
        db.Profiles.Add(profile);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<List<Activity>> ListAsync()
    {
        await using var db = Open();
        return await db.Activities.AsNoTracking().OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync();
    }

    public async Task<List<Activity>> ListAsync(DateOnly startDate, DateOnly endDate)
    {
        ValidateRange(startDate, endDate);
        await using var db = Open();
        return await db.Activities.AsNoTracking()
            .Where(x => x.Date >= startDate && x.Date <= endDate)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync();
    }

    public async Task<ActivitySummary> SummarizeAsync(DateOnly startDate, DateOnly endDate)
    {
        var activities = await ListAsync(startDate, endDate);
        return new ActivitySummary(startDate, endDate, activities.Count,
            activities.Sum(x => x.Minutes), activities.Select(x => x.Date).Distinct().Count());
    }

    private static void ValidateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
    }

    public Task SaveAsync(int id, string name, int minutes) => SaveAsync(id, name, minutes, null);

    public async Task SaveAsync(int id, string name, int minutes, DateOnly? date)
    {
        if (id < 0) throw new ArgumentException("Aktivite kimliği geçersiz.");
        ArgumentNullException.ThrowIfNull(name);
        await using var db = Open();
        var item = id == 0 ? new Activity() : await db.Activities.SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new InvalidOperationException("Aktivite bulunamadı. Listeyi yenileyin.");
        item.Name = name.Trim();
        item.Minutes = minutes;
        if (date.HasValue) item.Date = date.Value;
        item.Validate();
        if (id == 0)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(71924001)");
            var profile = await db.Profiles.FirstOrDefaultAsync();
            if (profile is null) { profile = new Profile { Name = "Kullanıcı" }; db.Profiles.Add(profile); }
            item.Profile = profile;
            db.Activities.Add(item);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return;
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = Open();
        await db.Activities.Where(x => x.Id == id).ExecuteDeleteAsync();
    }
}

