using FitTrack.Data;
using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;

static void Verify(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS " + message);
}

var standard = new ActivityService(AppMode.Standard);
var demo = new ActivityService(AppMode.Demo);
await standard.InitializeAsync();
await demo.InitializeAsync();
await Task.WhenAll(demo.InitializeAsync(), demo.InitializeAsync());
int initial = (await demo.ListAsync()).Count;
await demo.InitializeAsync();
Verify((await demo.ListAsync()).Count == initial, "Demo yeniden başlatma verileri çoğaltmıyor");
Verify(initial >= 14, "Sentetik Demo aktiviteleri mevcut");
await using var db = demo.Open();
Verify(await db.Profiles.AnyAsync(p => p.Name == "Demo Kullanıcı (Sentetik)"), "Demo profili ilişkili tabloda mevcut");
string marker = "Doğrulama " + Guid.NewGuid().ToString("N");
int id = 0;
try
{
    var activityDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-3));
    var before = await demo.SummarizeAsync(activityDate, activityDate);
    await demo.SaveAsync(0, marker, 25, activityDate);
    id = (await demo.ListAsync()).Single(x => x.Name == marker).Id;
    Verify(id > 0, "PostgreSQL ekleme ve listeleme");
    await demo.SaveAsync(id, marker, 40);
    Verify((await demo.ListAsync()).Single(x => x.Id == id).Minutes == 40, "PostgreSQL güncelleme");
    Verify((await demo.ListAsync()).Single(x => x.Id == id).Date == activityDate, "Eski çağrı güncellemede aktivite tarihini koruyor");
    IActivityHistory history = demo;
    var summary = await history.SummarizeAsync(activityDate, activityDate);
    Verify(summary.ActivityCount == before.ActivityCount + 1 && summary.TotalMinutes == before.TotalMinutes + 40,
        "Tarih aralığı özeti aktivite ve süre toplamını hesaplıyor");
    Verify(summary.ActiveDays == 1, "Özet aynı gündeki aktiviteleri tek aktif gün sayıyor");
    Verify((await history.ListAsync(activityDate.AddDays(1), activityDate.AddDays(1))).All(x => x.Id != id),
        "Tarih filtresi aralık dışını hariç tutuyor");
    try { await history.ListAsync(activityDate.AddDays(1), activityDate); throw new Exception("Tarih aralığı doğrulanmadı"); }
    catch (ArgumentException) { Console.WriteLine("PASS Ters tarih aralığı reddedildi"); }
    var empty = await history.SummarizeAsync(new DateOnly(1900, 1, 1), new DateOnly(1900, 1, 1));
    Verify(empty.ActivityCount == 0 && empty.TotalMinutes == 0 && empty.ActiveDays == 0, "Boş aralık özeti sıfır değerler döndürüyor");
    Verify(!(await standard.ListAsync()).Any(x => x.Name == marker), "Standard ve Demo verileri ayrı");
    try { await demo.SaveAsync(0, "", 0); throw new Exception("Doğrulama çalışmadı"); }
    catch (ArgumentException) { Console.WriteLine("PASS Geçersiz girdi reddedildi"); }
    await demo.DeleteAsync(id);
    Verify(!(await demo.ListAsync()).Any(x => x.Id == id), "PostgreSQL silme");
}
finally { if (id > 0) await demo.DeleteAsync(id); }
