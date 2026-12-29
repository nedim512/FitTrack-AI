using System.Globalization;
using FitTrack.Domain;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace FitTrack.Application;

public static class PdfReport
{
    static PdfReport() => GlobalFontSettings.FontResolver = new WindowsFontResolver();

    public static void Save(string path, Dashboard totals, string mode)
    {
        using var document = new PdfDocument();
        document.Info.Title = "FitTrack AI İşletme Özeti";
        var page = document.AddPage();
        using var graphics = XGraphics.FromPdfPage(page);
        var title = new XFont("Arial", 23, XFontStyleEx.Bold);
        var normal = new XFont("Arial", 12);
        var bold = new XFont("Arial", 12, XFontStyleEx.Bold);
        graphics.DrawString("FitTrack AI", title, XBrushes.DarkSlateBlue, new XPoint(48, 65));
        graphics.DrawString("Spor Salonu • İşletme Özeti", normal, XBrushes.Black, new XPoint(48, 95));
        graphics.DrawString($"Mod {mode}  |  {DateTime.Now:dd.MM.yyyy HH:mm}", normal, XBrushes.DimGray, new XPoint(48, 122));
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        var rows = new[] {
            ("Toplam üye", totals.TotalMembers.ToString()), ("Aktif üyelik", totals.ActiveMemberships.ToString()),
            ("7 günde bitecek üyelik", totals.ExpiringSoon.ToString()),
            ("Toplam tahsilat", totals.Revenue.ToString("N2", culture) + " TL"),
            ("Kalan borç", totals.Debt.ToString("N2", culture) + " TL"),
            ("Bugünkü ziyaret", totals.DailyVisits.ToString()) };
        double y = 180;
        foreach (var row in rows)
        {
            graphics.DrawRectangle(XBrushes.WhiteSmoke, 48, y - 22, 490, 40);
            graphics.DrawString(row.Item1, normal, XBrushes.Black, new XPoint(62, y));
            graphics.DrawString(row.Item2, bold, XBrushes.DarkSlateBlue, new XPoint(370, y)); y += 52;
        }
        graphics.DrawString("Tahsilat ve borç tüm kayıtları kapsar. Arşivlenen üyelerin geçmişi korunur.", new XFont("Arial", 9), XBrushes.DimGray, new XPoint(48, 540));
        document.Save(path);
    }

    private sealed class WindowsFontResolver : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new(bold ? "arialbd" : "arial");
        public byte[] GetFont(string faceName) => File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), faceName + ".ttf"));
    }
}
