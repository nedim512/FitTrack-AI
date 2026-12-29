using System.Text.RegularExpressions;

namespace FitTrack.Desktop;

public sealed partial class MainForm
{
    internal static readonly Icon BrandIcon = new(typeof(MainForm).Assembly.GetManifestResourceStream("FitTrack.Icon")!, 32, 32);
    private static readonly Image Logo = Image.FromStream(typeof(MainForm).Assembly.GetManifestResourceStream("FitTrack.Logo")!);
    private static bool dark;
    private static Color Tone(int light, int night) => Color.FromArgb((dark ? night : light) | unchecked((int)0xff000000));
    internal static Color Canvas => Tone(0xf2f4fb, 0x0d1022);
    internal static Color Surface => Tone(0xffffff, 0x171b33);
    internal static Color Ink => Tone(0x161b36, 0xeceefa);
    internal static Color Side => Tone(0x171c45, 0x090b19);
    internal static Color Blue => Tone(0x4a4ee0, 0x5559da);
    internal static Color Red => Tone(0xd6335c, 0xff6b8b);
    private static Color Amber => Tone(0xe89a0c, 0xffc24a);
    private static Color Teal => Tone(0x0f8269, 0x3fd0a8);
    private static Color Mint => Tone(0xd5f7f0, 0x153a38);
    private static Color Slate => Tone(0x596080, 0x9ea5c6);
    private static Color Line => Tone(0xe0e4f2, 0x2b3154);
    private static Font Display(int size) => new("Arial Narrow", size, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly List<Button> navigation = [];

    internal static Font Face(int size, bool bold = false) =>
        new("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

    private sealed class RoundedButton : Button
    {
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width < 14 || Height < 14) return;
            using var outline = new System.Drawing.Drawing2D.GraphicsPath();
            outline.AddRoundedRectangle(ClientRectangle, new Size(6, 6));
            Region = new Region(outline);
        }
    }

    private static void DrawIcon(Graphics g, string icon, Rectangle rect, Color color)
    {
        using var font = new Font("Segoe MDL2 Assets", 19, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, icon, font, rect, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void ApplyGridColors()
    {
        grid.BackgroundColor = grid.DefaultCellStyle.BackColor = grid.AlternatingRowsDefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.SelectionBackColor = Tone(0xe8eaff, 0x34396b);
        grid.GridColor = Line;
        var headers = grid.ColumnHeadersDefaultCellStyle;
        headers.ForeColor = headers.SelectionForeColor = Slate;
        headers.BackColor = headers.SelectionBackColor = Surface;
    }

    private void StyleGrid()
    {
        ApplyGridColors();
        grid.EnableHeadersVisualStyles = false;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.GridColor = Line;
        grid.ColumnHeadersHeight = 48;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = Face(14, true), ForeColor = Ink, SelectionForeColor = Ink,
            BackColor = Surface, SelectionBackColor = Surface, Padding = new Padding(6, 0, 0, 0)
        };
        grid.RowTemplate.MinimumHeight = 49;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Padding = new Padding(7, 7, 7, 7);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.SelectionBackColor = Tone(0xe8eaff, 0x34396b);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Durum"
                || e.Value is not string value || e.Graphics is not { } g) return;
            var (bg, fg) = value switch
            {
                "Aktif" or "İçeride" or "Geçerli" => (Mint, Teal),
                "Planlandı" or "Çıktı" => (Tone(0xe8eaff, 0x34396b), Ink),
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
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Surface, Padding = new Padding(30) };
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
