using FitTrack.Data;
using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Application;

public sealed class GymService(AppMode mode)
{
    public AppMode Mode => mode;
    public FitTrackContext Open()
    {
        string key = mode == AppMode.Demo ? "FITTRACK_DEMO_CONNECTION" : "FITTRACK_STANDARD_CONNECTION";
        string connection = Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException($"{key} ayarlanmalıdır.");
        var parsed = new Npgsql.NpgsqlConnectionStringBuilder(connection);
        if (parsed.Database != (mode == AppMode.Demo ? "fittrack_demo" : "fittrack_standard"))
            throw new InvalidOperationException("Seçilen mod ile veritabanı adı eşleşmiyor.");
        return new(new DbContextOptionsBuilder<FitTrackContext>().UseNpgsql(connection).Options);
    }

    public async Task InitializeAsync()
    {
        await using var db = Open();
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(71924000)");
        try
        {
            await db.Database.EnsureCreatedAsync();
            await GymSchema.UpgradeAsync(db);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(71924000)");
        }
        if (mode != AppMode.Demo) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockAsync(db);
        if (await db.Members.AnyAsync()) return;
        var packages = new[] {
            new Package { Name = "Aylık Fitness", Days = 30, Price = 1200 },
            new Package { Name = "Üç Aylık Fitness", Days = 90, Price = 3000 },
            new Package { Name = "Yıllık Fitness", Days = 365, Price = 10000 } };
        db.Packages.AddRange(packages);
        var today = DateOnly.FromDateTime(DateTime.Today);
        for (int i = 0; i < 12; i++)
        {
            var member = new Member { FullName = $"Demo Üye {i + 1:00}", Phone = $"050000000{i:00}", IsActive = i != 11 };
            var membership = new Membership
            {
                Member = member,
                Package = packages[0],
                StartDate = today.AddDays(-25 + i),
                EndDate = today.AddDays(4 + i),
                Fee = 1200
            };
            db.Memberships.Add(membership);
            db.Payments.Add(new Payment { Membership = membership, Amount = i % 2 == 0 ? 1200 : 600 });
            if (i < 4) db.Visits.Add(new Visit
            {
                Member = member,
                Membership = membership,
                EnteredAt = DateTime.UtcNow.AddHours(-2),
                ExitedAt = DateTime.UtcNow.AddHours(-1)
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static Task LockAsync(FitTrackContext db) => db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(71924003)");

    public async Task<List<Member>> MembersAsync(string search = "", bool includeDeleted = false)
    {
        await using var db = Open();
        return await db.Members.AsNoTracking().Where(x => (includeDeleted || !x.IsDeleted)
            && (x.FullName.ToLower().Contains(search.ToLower()) || x.Phone.Contains(search)))
            .OrderBy(x => x.FullName).ToListAsync();
    }
    public async Task<List<Package>> PackagesAsync()
    {
        await using var db = Open();
        return await db.Packages.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }
    public async Task<List<Membership>> MembershipsAsync()
    {
        await using var db = Open();
        return await db.Memberships.AsNoTracking().Include(x => x.Member).Include(x => x.Package).OrderByDescending(x => x.Id).ToListAsync();
    }
    public async Task<List<Payment>> PaymentsAsync()
    {
        await using var db = Open();
        return await db.Payments.AsNoTracking().Include(x => x.Membership).ThenInclude(x => x.Member).OrderByDescending(x => x.PaidAt).ToListAsync();
    }
    public async Task<IEnumerable<DateTime>> RecentVisitDaysAsync()
    {
        await using var db = Open();
        var start = DateTime.Today.AddDays(-6).ToUniversalTime();
        var times = await db.Visits.Where(v => v.EnteredAt >= start).Select(v => v.EnteredAt).ToListAsync();
        return times.Select(time => time.ToLocalTime().Date);
    }

    public async Task<List<Visit>> VisitsAsync()
    {
        await using var db = Open();
        return await db.Visits.AsNoTracking().Include(x => x.Member).OrderByDescending(x => x.EnteredAt).ToListAsync();
    }

    public async Task SaveMemberAsync(int id, string name, string phone, bool active)
    {
        name = name.Trim(); phone = phone.Trim();
        if (name.Length is < 2 or > 120 || phone.Length > 30) throw new ArgumentException("Ad soyad 2–120, telefon en fazla 30 karakter olmalıdır.");
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockAsync(db);
        var member = id == 0 ? new Member() : await db.Members.SingleAsync(x => x.Id == id && !x.IsDeleted);
        member.FullName = name; member.Phone = phone; member.IsActive = active;
        if (id == 0) db.Members.Add(member);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task ArchiveMemberAsync(int id)
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var member = await db.Members.SingleAsync(x => x.Id == id);
        member.IsDeleted = true; member.IsActive = false;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task SavePackageAsync(int id, string name, int days, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120 || days is < 1 or > 3650 || price < 0 || price > 99999999)
            throw new ArgumentException("Paket adı, süre (1–3650 gün) ve fiyat geçerli olmalıdır.");
        await using var db = Open();
        var package = id == 0 ? new Package() : await db.Packages.SingleAsync(x => x.Id == id);
        package.Name = name.Trim(); package.Days = days; package.Price = decimal.Round(price, 2);
        if (id == 0) db.Packages.Add(package);
        await db.SaveChangesAsync();
    }
    public async Task StartMembershipAsync(int memberId, int packageId, DateOnly start)
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var member = await db.Members.SingleAsync(x => x.Id == memberId);
        if (!member.IsActive || member.IsDeleted) throw new InvalidOperationException("Pasif veya arşivlenmiş üyeye üyelik başlatılamaz.");
        var package = await db.Packages.SingleAsync(x => x.Id == packageId);
        DateOnly end = start.AddDays(package.Days - 1);
        if (await db.Memberships.AnyAsync(x => x.MemberId == memberId && !x.IsCancelled && (x.FrozenOn != null || (x.StartDate <= end && x.EndDate >= start))))
            throw new InvalidOperationException("Bu tarih aralığında mevcut veya dondurulmuş üyelik var.");
        db.Memberships.Add(new Membership { MemberId = memberId, PackageId = packageId, StartDate = start, EndDate = end, Fee = package.Price });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task RenewAsync(int membershipId)
    {
        await using var db = Open();
        var membership = await db.Memberships.SingleAsync(x => x.Id == membershipId);
        if (membership.FrozenOn != null) throw new InvalidOperationException("Önce üyeliği devam ettirin.");
        var today = DateOnly.FromDateTime(DateTime.Today);
        await StartMembershipAsync(membership.MemberId, membership.PackageId, membership.EndDate >= today && !membership.IsCancelled ? membership.EndDate.AddDays(1) : today);
    }
    public async Task ChangeMembershipAsync(int id, bool cancel)
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var membership = await db.Memberships.SingleAsync(x => x.Id == id);
        if (membership.IsCancelled) throw new InvalidOperationException("Üyelik zaten iptal edilmiş.");
        if (await db.Visits.AnyAsync(x => x.MembershipId == id && x.ExitedAt == null))
            throw new InvalidOperationException("Önce açık ziyaretin çıkışını kaydedin.");
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (cancel) { membership.IsCancelled = true; membership.FrozenOn = null; }
        else if (membership.FrozenOn is { } frozen)
        {
            var end = membership.EndDate.AddDays(today.DayNumber - frozen.DayNumber);
            if (await db.Memberships.AnyAsync(x => x.Id != id && x.MemberId == membership.MemberId && !x.IsCancelled && x.StartDate <= end && x.EndDate >= membership.StartDate))
                throw new InvalidOperationException("Uzatılan süre başka üyelikle çakışıyor.");
            membership.EndDate = end; membership.FrozenOn = null;
        }
        else
        {
            if (membership.StartDate > today || membership.EndDate < today) throw new InvalidOperationException("Yalnızca geçerli üyelik dondurulabilir.");
            membership.FrozenOn = today;
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task PayAsync(int membershipId, decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount) throw new ArgumentException("Tahsilat pozitif ve en fazla iki ondalıklı olmalıdır.");
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var membership = await db.Memberships.SingleAsync(x => x.Id == membershipId);
        decimal paid = await db.Payments.Where(x => x.MembershipId == membershipId).SumAsync(x => x.Amount);
        if (amount > membership.Fee - paid) throw new InvalidOperationException("Tahsilat kalan borcu aşamaz.");
        db.Payments.Add(new Payment { MembershipId = membershipId, Amount = amount });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task CheckInAsync(int memberId)
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var member = await db.Members.SingleAsync(x => x.Id == memberId);
        if (member.IsDeleted || !member.IsActive) throw new InvalidOperationException("Üye pasif veya arşivlenmiş.");
        if (await db.Visits.AnyAsync(x => x.MemberId == memberId && x.ExitedAt == null)) throw new InvalidOperationException("Üyenin açık girişi var.");
        var today = DateOnly.FromDateTime(DateTime.Today);
        var membership = await db.Memberships.FirstOrDefaultAsync(x => x.MemberId == memberId && !x.IsCancelled && x.FrozenOn == null && x.StartDate <= today && x.EndDate >= today)
            ?? throw new InvalidOperationException("Geçerli üyelik bulunamadı.");
        db.Visits.Add(new Visit { MemberId = memberId, MembershipId = membership.Id });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task CheckOutAsync(int memberId)
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(); await LockAsync(db);
        var visit = await db.Visits.SingleOrDefaultAsync(x => x.MemberId == memberId && x.ExitedAt == null)
            ?? throw new InvalidOperationException("Açık giriş bulunamadı.");
        visit.ExitedAt = DateTime.UtcNow; await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<Dashboard> DashboardAsync()
    {
        await using var db = Open();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dayStart = DateTime.Today.ToUniversalTime(); var dayEnd = DateTime.Today.AddDays(1).ToUniversalTime();
        var valid = db.Memberships.Where(x => !x.IsCancelled && x.FrozenOn == null && x.Member.IsActive && !x.Member.IsDeleted && x.StartDate <= today && x.EndDate >= today);
        decimal revenue = await db.Payments.SumAsync(x => x.Amount);
        var result = new Dashboard(await db.Members.CountAsync(x => !x.IsDeleted), await valid.CountAsync(),
            await valid.CountAsync(x => x.EndDate <= today.AddDays(7)), revenue,
            await db.Memberships.SumAsync(x => x.Fee) - revenue,
            await db.Visits.CountAsync(x => x.EnteredAt >= dayStart && x.EnteredAt < dayEnd));
        await tx.CommitAsync(); return result;
    }
}
