using FitTrack.Domain;
using System.Globalization;
using System.Drawing.Drawing2D;

namespace FitTrack.Desktop;

public sealed partial class MainForm
{
    private sealed class Tile : Panel
    {
        public Tile()
        {
            DoubleBuffered = ResizeRedraw = true;
            BackColor = Color.White;
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 0, 14, 14);
        }
    }

    private static Control DashboardView(Dashboard totals, IEnumerable<DateTime> dates)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, AutoScroll = true };
        for (int i = 0; i < 3; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        void Metric(string label, string value, string icon, bool warning = false)
        {
            var card = new Tile { Padding = new Padding(17, 14, 10, 6) };
            var number = new Label { Text = value, Dock = DockStyle.Fill, Font = Face(value.Length > 16 ? 15 : value.Length > 12 ? 19 : 26, true) };
            card.Controls.Add(number);
            var row = new Panel { Dock = DockStyle.Top, Height = 40 };
            row.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, ForeColor = Slate });
            card.Controls.Add(row);
            var badge = new Panel { Dock = DockStyle.Right, Width = 44 };
            badge.Paint += (_, e) =>
            {
                var rect = new Rectangle(0, 0, 40, 40);
                using var brush = new SolidBrush(warning ? Color.PapayaWhip : Mint);
                e.Graphics.FillRoundedRectangle(brush, rect, new Size(10, 10));
                DrawIcon(e.Graphics, icon, rect, warning ? Color.SaddleBrown : Teal);
            };
            row.Controls.Add(badge);
            layout.Controls.Add(card);
        }
        Metric("Toplam üye", totals.TotalMembers.ToString(), "\uE716");
        Metric("Aktif üyelik", totals.ActiveMemberships.ToString(), "\uE73E");
        Metric("7 günde bitecek", totals.ExpiringSoon.ToString(), "\uE787", true);
        Metric("Toplam tahsilat", Money(totals.Revenue), "\uE8C7");
        Metric("Kalan borç", Money(totals.Debt), "\uE823", true);
        Metric("Bugünkü ziyaret", totals.DailyVisits.ToString(), "\uE81B");

        var days = Enumerable.Range(-6, 7).Select(i => DateTime.Today.AddDays(i)).ToArray();
        var counts = dates.CountBy(d => d).ToDictionary();
        var visits = days.Select(d => counts.GetValueOrDefault(d)).ToArray();
        var bars = new Tile { MinimumSize = new Size(0, 205) };
        bars.Paint += (_, e) =>
        {
            var g = e.Graphics;
            using var title = Face(18, true);
            using var small = Face(13);
            using var teal = new SolidBrush(Teal);
            TextRenderer.DrawText(g, "Ziyaretler  ·  Son 7 gün", title, new Point(16, 14), Ink);
            int baseline = bars.Height - 42, step = (bars.Width - 32) / 7;
            g.DrawLine(Pens.LightGray, 16, baseline, bars.Width - 16, baseline);
            for (int i = 0; i < days.Length; i++)
            {
                int x = 16 + i * step;
                int h = (int)((baseline - 78) * (double)visits[i] / Math.Max(1, visits.Max()));
                g.FillRectangle(i == 6 ? teal : Brushes.MediumTurquoise, x + step / 4, baseline - h, step / 2, h);
                TextRenderer.DrawText(g, visits[i].ToString(), small, new Rectangle(x, baseline - h - 22, step, 21), Ink, TextFormatFlags.HorizontalCenter);
                var label = i == 6 ? "Bugün" : days[i].ToString("ddd", CultureInfo.GetCultureInfo("tr-TR"));
                TextRenderer.DrawText(g, label, small, new Rectangle(x, baseline + 8, step, 24), Slate, TextFormatFlags.HorizontalCenter);
            }
        };
        layout.Controls.Add(bars, 0, 2);
        layout.SetColumnSpan(bars, 2);
        var ring = new Tile { MinimumSize = bars.MinimumSize };
        ring.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var title = Face(18, true);
            using var caption = Face(14);
            using var background = new Pen(Color.FromArgb(222, 232, 242), 15);
            using var arc = new Pen(Teal, 15);
            TextRenderer.DrawText(g, "Tahsilat oranı", title, new Point(16, 14), Ink);
            int d = Math.Max(1, Math.Min(ring.Width - 66, ring.Height - 111));
            var box = new Rectangle((ring.Width - d) / 2, 58, d, d);
            g.DrawEllipse(background, box);
            decimal sum = totals.Revenue + totals.Debt;
            decimal rate = sum > 0 ? totals.Revenue / sum : 0;
            if (rate > 0) g.DrawArc(arc, box, -90, 360 * (float)rate);
            TextRenderer.DrawText(g, sum > 0 ? $"%{rate * 100:0.#}" : "—", title, box, Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "Tahsilat / (Tahsilat + Borç)", caption, new Rectangle(0, ring.Height - 32, ring.Width, 25), Slate, TextFormatFlags.HorizontalCenter);
        };
        layout.Controls.Add(ring, 2, 2);
        return layout;
    }
}
