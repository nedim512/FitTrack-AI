using FitTrack.Domain;
using System.Globalization;
using System.Drawing.Drawing2D;

namespace FitTrack.Desktop;

public sealed partial class MainForm
{
    private sealed class Tile : Panel
    {
        internal Color? Accent;
        public Tile()
        {
            DoubleBuffered = ResizeRedraw = true;
            BackColor = Surface;
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 0, 12, 14);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 3 || Height < 3) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var border = new Pen(Line);
            g.DrawRoundedRectangle(border, new Rectangle(0, 0, Width - 1, Height - 1), new Size(11, 11));
            if (Accent is Color color)
            {
                using var brush = new SolidBrush(color);
                g.FillRectangle(brush, 3, 0, Width - 6, 5);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width < 24 || Height < 24) return;
            using var path = new GraphicsPath();
            path.AddRoundedRectangle(ClientRectangle, new Size(11, 11));
            Region = new Region(path);
        }
    }

    private static Label Caption(string text, Font font, Color color, int height) => new()
    {
        Text = text, Font = font, ForeColor = color, AutoEllipsis = true,
        Dock = DockStyle.Top, Height = height, TextAlign = ContentAlignment.MiddleLeft
    };

    private static Tile Box(string title, Control body)
    {
        var tile = new Tile { Padding = new Padding(18, 10, 18, 12) };
        tile.Controls.Add(body);
        tile.Controls.Add(Caption(title, Display(22), Ink, 38));
        return tile;
    }

    private static Tile Metric(string label, string value, Color accent)
    {
        int Mix(int a, int b) => (a * 89 + b * 11) / 100;
        var card = new Tile
        {
            Accent = accent, Padding = new Padding(16, 10, 8, 4),
            BackColor = Color.FromArgb(Mix(Surface.R, accent.R), Mix(Surface.G, accent.G), Mix(Surface.B, accent.B))
        };
        card.Controls.Add(Caption(label, Face(15), Ink, 26));
        card.Controls.Add(Caption(value, Display(value.Length > 10 ? 25 : 36), Ink, 46));
        return card;
    }

    private Control DashboardView(Dashboard totals, List<Payment> payments, IEnumerable<DateTime> dates)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var latest = memberships.Where(x => !x.IsCancelled && !x.Member.IsDeleted && x.Member.IsActive)
            .GroupBy(x => x.MemberId).Select(g => g.MaxBy(m => m.EndDate)!)
            .Where(m => m.FrozenOn == null).OrderBy(m => m.EndDate).ToArray();
        var soon = latest.Where(m => m.EndDate <= today.AddDays(7)).ToArray();
        var months = Enumerable.Range(-5, 6).Select(i => DateTime.Today.AddMonths(i)).ToArray();
        var paid = payments.GroupBy(p => p.PaidAt.ToLocalTime().ToString("yyyyMM"))
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var amounts = months.Select(m => paid.GetValueOrDefault(m.ToString("yyyyMM"))).ToArray();
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 950, ColumnCount = 4, RowCount = 4 };
        for (int i = 0; i < 4; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        foreach (int h in new[] { 110, 447, 110, 283 }) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        viewport.Controls.Add(layout);
        layout.Controls.Add(Metric("Aktif üyelik", totals.ActiveMemberships.ToString(), Teal));
        layout.Controls.Add(Metric("7 gün içinde bitecek", totals.ExpiringSoon.ToString(), Amber));
        layout.Controls.Add(Metric("Süresi dolmuş", soon.Count(x => x.EndDate < today).ToString(), Red));
        layout.Controls.Add(Metric("Bu ayki tahsilat", amounts.Last().ToString("#,0.##", tr) + " ₺", Blue));

        void Pair(Control box, int column, int row)
        {
            layout.Controls.Add(box, column, row);
            layout.SetColumnSpan(box, 2);
        }

        var contacts = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        if (soon.Length == 0)
            contacts.Controls.Add(Caption("Yaklaşan veya geçmiş bitiş yok.", Face(14), Slate, 48));
        foreach (var m in soon.Reverse())
        {
            int left = m.EndDate.DayNumber - today.DayNumber;
            var row = new Panel { Dock = DockStyle.Top, Height = 76, Padding = new Padding(0, 14, 0, 14) };
            row.Paint += (_, e) => { using var line = new Pen(Line); e.Graphics.DrawLine(line, 0, 0, row.Width, 0); };
            var identity = new Panel { Dock = DockStyle.Fill };
            identity.Controls.Add(Caption(m.Member.Phone, Face(13), Slate, 22));
            identity.Controls.Add(Caption(m.Member.FullName, Face(15, true), Ink, 26));
            var meter = new Panel { Dock = DockStyle.Right, Width = 134 };
            string remaining = left < 0 ? $"{-left} gün önce bitti" : left == 0 ? "Bugün bitiyor" : $"{left} gün kaldı";
            meter.Controls.Add(Caption(remaining, Face(13), Ink, 29));
            meter.Paint += (_, e) =>
            {
                using var track = new SolidBrush(Line);
                using var fill = new SolidBrush(left < 0 ? Red : Amber);
                e.Graphics.FillRectangle(track, 3, 34, 116, 7);
                int length = Math.Max(1, m.EndDate.DayNumber - m.StartDate.DayNumber);
                e.Graphics.FillRectangle(fill, 3, 34, left < 0 ? 116 : Math.Min(116, 116 * left / length), 7);
            };
            var renew = Button("Yenile", async () =>
            {
                if (!Confirm($"{m.Member.FullName} için {m.Package.Name} üyeliği yenilensin mi?")) return;
                await Service.RenewAsync(m.Id);
                await RefreshAsync();
            });
            renew.AccessibleName = $"{m.Member.FullName} üyeliğini yenile";
            renew.Dock = DockStyle.Right;
            renew.AutoSize = false;
            renew.Width = 71;
            renew.Padding = Padding.Empty;
            renew.Font = Face(14, true);
            row.Controls.Add(identity);
            row.Controls.Add(meter);
            row.Controls.Add(renew);
            contacts.Controls.Add(row);
        }
        Pair(Box("Aranacak üyeler", contacts), 0, 1);

        var chart = new Panel { Dock = DockStyle.Top, Height = 183 };
        chart.Paint += (_, e) =>
        {
            var g = e.Graphics;
            int step = Math.Max(1, chart.Width / 6);
            using var font = Face(13);
            for (int i = 0; i < 6; i++)
            {
                int x = step * i;
                int h = (int)(125 * amounts[i] / Math.Max(1, amounts.Max()));
                var rect = new Rectangle(x + 5, 151 - h, Math.Max(1, step - 10), h);
                if (h > 0)
                {
                    using var gradient = new LinearGradientBrush(rect, Blue, Teal, 90f);
                    g.FillRoundedRectangle(gradient, rect, new Size(4, Math.Min(4, h)));
                }
                string amount = amounts[i] >= 1000 ? (amounts[i] / 1000).ToString("0.#", tr) + " bin" : amounts[i].ToString("0.##", tr);
                TextRenderer.DrawText(g, amount, font, new Rectangle(x, 128 - h, step, 22), Slate, TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(g, months[i].ToString("MMM", tr), font, new Rectangle(x, 157, step, 22), Slate, TextFormatFlags.HorizontalCenter);
            }
        };
        chart.Resize += (_, _) => chart.Invalidate();
        var distribution = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var colors = new[] { Teal, Amber, Blue, Red };
        var active = memberships.Where(m => MembershipStatus(m) == "Geçerli").ToLookup(m => m.PackageId);
        for (int i = packages.Count - 1; i >= 0; i--)
        {
            var pack = packages[i];
            int count = active[pack.Id].Select(m => m.MemberId).Distinct().Count();
            var line = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(22, 1, 0, 0) };
            var color = colors[i % colors.Length];
            line.Paint += (_, e) =>
            {
                using var pen = new Pen(color, 4);
                using var edge = new Pen(Line);
                e.Graphics.DrawLine(edge, 0, 0, line.Width, 0);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawEllipse(pen, 4, 14, 11, 11);
            };
            var name = Caption(pack.Name, Face(15), Ink, 40);
            name.Dock = DockStyle.Fill;
            line.Controls.Add(name);
            line.Controls.Add(new Label { Text = $"{count} üye", Dock = DockStyle.Right, Width = 85, TextAlign = ContentAlignment.MiddleRight, Font = Face(15,true) });
            distribution.Controls.Add(line);
        }
        var right = new Panel { Dock = DockStyle.Fill };
        right.Controls.Add(distribution);
        right.Controls.Add(Caption("Paket dağılımı", Display(22), Ink, 46));
        right.Controls.Add(chart);
        Pair(Box("Son 6 ayın tahsilatı", right), 2, 1);
        layout.Controls.Add(Metric("Toplam üye", totals.TotalMembers.ToString(), Blue), 0, 2);
        layout.Controls.Add(Metric("Toplam tahsilat", Money(totals.Revenue), Teal), 1, 2);
        layout.Controls.Add(Metric("Kalan borç", Money(totals.Debt), Red), 2, 2);
        layout.Controls.Add(Metric("Bugünkü ziyaret", totals.DailyVisits.ToString(), Amber), 3, 2);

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
        Pair(bars, 0, 3);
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
        Pair(ring, 2, 3);
        return viewport;
    }
}
