using System.Text.RegularExpressions;

namespace FitTrack.Desktop;

public sealed partial class MainForm
{
    internal static readonly Color Ink = Color.FromArgb(25, 49, 76);
    internal static readonly Color Teal = Color.FromArgb(0, 116, 111);
    internal static readonly Color Mint = Color.FromArgb(213, 247, 240);
    private static readonly Color Slate = Color.FromArgb(75, 97, 123);
    private readonly List<Button> navigation = [];

    internal static Font Face(int size, bool bold = false) =>
        new("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

    private static void DrawIcon(Graphics g, string icon, Rectangle rect, Color color)
    {
        using var font = new Font("Segoe MDL2 Assets", 19, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, icon, font, rect, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void StyleGrid()
    {
        grid.EnableHeadersVisualStyles = false;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.GridColor = Color.FromArgb(228, 235, 243);
        grid.ColumnHeadersHeight = 48;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = Face(14, true), ForeColor = Ink, SelectionForeColor = Ink,
            BackColor = Color.AliceBlue, SelectionBackColor = Color.AliceBlue, Padding = new Padding(6, 0, 0, 0)
        };
        grid.RowTemplate.MinimumHeight = 49;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Padding = new Padding(7, 7, 7, 7);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(222, 239, 251);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Durum"
                || e.Value is not string value || e.Graphics is not { } g) return;
            var (bg, fg) = value switch
            {
                "Aktif" or "İçeride" or "Geçerli" => (Mint, Teal),
                "Planlandı" or "Çıktı" => (Color.Lavender, Ink),
                "Donduruldu" => (Color.PapayaWhip, Color.SaddleBrown),
                _ => (Color.MistyRose, Color.Maroon)
            };
            e.PaintBackground(e.CellBounds, true);
            var r = new Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top + (e.CellBounds.Height - 28) / 2, 122, 28);
            using var brush = new SolidBrush(bg);
            using var dot = new SolidBrush(fg);
            using var font = Face(14, true);
            g.FillRoundedRectangle(brush, r, new Size(12, 12));
            g.FillEllipse(dot, r.X + 10, r.Y + 11, 7, 7);
            r.X += 21;
            TextRenderer.DrawText(g, value, font, r, fg, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            e.Handled = true;
        };
    }

    private static Panel ReadingPanel(string caption, Control body)
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(30) };
        panel.Controls.Add(body);
        panel.Controls.Add(new Label { Text = caption, Font = Face(14, true), ForeColor = Teal, Dock = DockStyle.Top, Height = 48 });
        return panel;
    }

    private void RenderAnalysis(string markdown)
    {
        analysis.Clear();
        using var normal = Face(17);
        using var strong = Face(17, true);
        using var title = Face(24, true);
        using var subtitle = Face(19, true);
        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            var text = line.Trim();
            var heading = Regex.Match(text, @"^(#{1,6})\s+");
            var bullet = Regex.IsMatch(text, @"^[-*+]\s+");
            if (heading.Success) text = text[heading.Length..];
            if (bullet) text = "•   " + text[2..].TrimStart();
            if (text is "---" or "***") text = "";
            var font = heading.Success ? (heading.Length <= 3 ? title : subtitle) : normal;
            analysis.SelectionIndent = bullet ? 12 : 0;
            analysis.SelectionHangingIndent = bullet ? 21 : 0;
            var parts = Regex.Split(text, @"(\*\*[^*]+\*\*|__[^_]+__|\*[^*]+\*|\x60[^\x60]+\x60)");
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                bool emphasis = i % 2 == 1;
                int trim = part.StartsWith("**") || part.StartsWith("__") ? 2 : 1;
                analysis.SelectionFont = emphasis && !heading.Success ? strong : font;
                analysis.SelectionColor = heading.Success ? Teal : Ink;
                analysis.SelectedText = emphasis ? part[trim..^trim] : part;
            }
            analysis.SelectedText = "\n";
        }
        analysis.Select(0, 0);
        analysis.ScrollToCaret();
    }
}
