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
    await demo.SaveAsync(0, marker, 25);
    id = (await demo.ListAsync()).Single(x => x.Name == marker).Id;
    Verify(id > 0, "PostgreSQL ekleme ve listeleme");
    await demo.SaveAsync(id, marker, 40);
    Verify((await demo.ListAsync()).Single(x => x.Id == id).Minutes == 40, "PostgreSQL güncelleme");
    Verify(!(await standard.ListAsync()).Any(x => x.Name == marker), "Standard ve Demo verileri ayrı");
    try { await demo.SaveAsync(0, "", 0); throw new Exception("Doğrulama çalışmadı"); }
    catch (ArgumentException) { Console.WriteLine("PASS Geçersiz girdi reddedildi"); }
    await demo.DeleteAsync(id);
    Verify(!(await demo.ListAsync()).Any(x => x.Id == id), "PostgreSQL silme");
}
finally { if (id > 0) await demo.DeleteAsync(id); }
