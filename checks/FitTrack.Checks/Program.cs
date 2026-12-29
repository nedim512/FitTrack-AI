using FitTrack.Application;
using FitTrack.Data;
using FitTrack.Domain;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;

int count = 0;
void Verify(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    count++; Console.WriteLine("PASS " + message);
}
async Task Reject(Func<Task> action, string message)
{
    try { await action(); }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { Verify(true, message); return; }
    throw new Exception(message);
}
var demo = new GymService(AppMode.Demo);
var standard = new GymService(AppMode.Standard);
await standard.InitializeAsync(); await demo.InitializeAsync();
int seedCount = (await demo.MembersAsync()).Count;
await Task.WhenAll(demo.InitializeAsync(), demo.InitializeAsync());
Verify((await demo.MembersAsync()).Count == seedCount && seedCount >= 12, "Demo başlangıcı idempotent");
string marker = "Test " + Guid.NewGuid().ToString("N");
int memberId = 0, packageId = 0;
await using var db = demo.Open();
try
{
    await Reject(() => demo.SaveMemberAsync(0, "", "", true), "Boş üye adı reddediliyor");
    await demo.SaveMemberAsync(0, marker, "05000000000", true);
    memberId = (await demo.MembersAsync(marker)).Single().Id;
    Verify(memberId > 0, "Üye ekleme ve arama");
    await demo.SaveMemberAsync(memberId, marker + " Güncel", "05000000001", false);
    Verify(!(await demo.MembersAsync(marker)).Single().IsActive, "Üye düzenleme ve pasif yapma");
    await Reject(() => demo.SavePackageAsync(0, "", 0, -1), "Geçersiz paket reddediliyor");
    await demo.SavePackageAsync(0, marker, 30, 100);
    packageId = (await demo.PackagesAsync()).Single(x => x.Name == marker).Id;
    await demo.SavePackageAsync(packageId, marker, 31, 200);
    Verify((await demo.PackagesAsync()).Single(x => x.Id == packageId).Days == 31, "Paket ekleme ve düzenleme");
    var today = DateOnly.FromDateTime(DateTime.Today);
    await Reject(() => demo.StartMembershipAsync(memberId, packageId, today), "Pasif üyeye üyelik reddediliyor");
    await demo.SaveMemberAsync(memberId, marker, "05000000001", true);
    await demo.StartMembershipAsync(memberId, packageId, today);
    var membership = (await demo.MembershipsAsync()).Single(x => x.MemberId == memberId);
    Verify(membership.EndDate == today.AddDays(30) && membership.Fee == 200, "Üyelik tarihleri ve ücret kaydı");
    await demo.SavePackageAsync(packageId, marker, 31, 300);
    Verify((await demo.MembershipsAsync()).Single(x => x.Id == membership.Id).Fee == 200, "Paket değişince eski üyelik ücreti korunuyor");
    await Reject(() => demo.StartMembershipAsync(memberId, packageId, today), "Çakışan üyelik reddediliyor");
    var before = await demo.DashboardAsync();
    await demo.PayAsync(membership.Id, 75);
    var after = await demo.DashboardAsync();
    Verify(after.Revenue == before.Revenue + 75 && after.Debt == before.Debt - 75, "Kısmi tahsilat ve borç hesabı");
    await Reject(() => demo.PayAsync(membership.Id, 126), "Fazla tahsilat reddediliyor");
    await Reject(() => demo.PayAsync(membership.Id, 0), "Sıfır tahsilat reddediliyor");
    await demo.ChangeMembershipAsync(membership.Id, false);
    await Reject(() => demo.CheckInAsync(memberId), "Dondurulmuş üyeliğe giriş reddediliyor");
    await demo.ChangeMembershipAsync(membership.Id, false);
    await demo.CheckInAsync(memberId);
    await Reject(() => demo.CheckInAsync(memberId), "Tekrarlanan açık giriş reddediliyor");
    Verify((await demo.DashboardAsync()).DailyVisits == after.DailyVisits + 1, "Günlük ziyaret sayısı");
    await Reject(() => demo.ChangeMembershipAsync(membership.Id, true), "Açık ziyaret varken iptal reddediliyor");
    await demo.CheckOutAsync(memberId);
    Verify((await demo.VisitsAsync()).Single(x => x.MemberId == memberId).ExitedAt != null, "Çıkış kaydı");
    await demo.RenewAsync(membership.Id);
    Verify((await demo.MembershipsAsync()).Count(x => x.MemberId == memberId) == 2, "Üyelik yenileme geçmişi koruyor");
    await demo.ChangeMembershipAsync(membership.Id, true);
    await Reject(() => demo.CheckInAsync(memberId), "İptal üyeliğe giriş reddediliyor");
    await demo.ArchiveMemberAsync(memberId);
    Verify(!(await demo.MembersAsync(marker)).Any(), "Arşivlenen üye normal listeden gizleniyor");
    Verify((await demo.MembershipsAsync()).Any(x => x.MemberId == memberId) && (await demo.PaymentsAsync()).Any(x => x.MembershipId == membership.Id), "Arşivleme ödeme ve üyelik geçmişini koruyor");
    Verify(!(await standard.MembersAsync(marker)).Any(), "Standard ve Demo ayrımı");
    string pdf = Path.Combine(Path.GetTempPath(), "FitTrack-check.pdf");
    PdfReport.Save(pdf, after, "Demo");
    Verify(File.ReadAllBytes(pdf).Take(5).SequenceEqual(Encoding.ASCII.GetBytes("%PDF-")), "Gerçek PDF üretimi");
    var oldKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    var oldModel = Environment.GetEnvironmentVariable("GEMINI_MODEL");
    try
    {
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", "test-key");
        Environment.SetEnvironmentVariable("GEMINI_MODEL", "test-model");
        var handler = new StubHandler();
        var result = await new GeminiAssistant(new HttpClient(handler)).AnalyzeAsync(after);
        Verify(result == "Test analiz" && !handler.Body.Contains(marker) && handler.Body.Contains("TotalMembers"), "Gemini istek/yanıt ve anonim toplu veri sözleşmesi (taklit HTTP)");
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
        await Reject(() => new GeminiAssistant().AnalyzeAsync(after), "Eksik Gemini anahtarı açık hata veriyor");
    }
    finally { Environment.SetEnvironmentVariable("GEMINI_API_KEY", oldKey); Environment.SetEnvironmentVariable("GEMINI_MODEL", oldModel); }
}
finally
{
    // Remove only records created by this test, in FK dependency order.
    await db.Visits.Where(x => x.MemberId == memberId).ExecuteDeleteAsync();
    await db.Payments.Where(x => x.Membership.MemberId == memberId).ExecuteDeleteAsync();
    await db.Memberships.Where(x => x.MemberId == memberId).ExecuteDeleteAsync();
    await db.Members.Where(x => x.Id == memberId).ExecuteDeleteAsync();
    await db.Packages.Where(x => x.Id == packageId).ExecuteDeleteAsync();
}
Console.WriteLine($"{count} kontrol geçti.");

sealed class StubHandler : HttpMessageHandler
{
    public string Body { get; private set; } = "";
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Body = await request.Content!.ReadAsStringAsync(token);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Test analiz\"}]}}]}") };
    }
}
