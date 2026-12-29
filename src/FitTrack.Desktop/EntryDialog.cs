namespace FitTrack.Desktop;

public sealed record Choice(int Id, string Label);

public sealed class EntryDialog : Form
{
    private readonly FlowLayoutPanel fields = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(24) };
    public EntryDialog(string title)
    {
        Icon = MainForm.BrandIcon;
        Text = title; Size = new Size(500, 460); StartPosition = FormStartPosition.CenterParent;
        Font = MainForm.Face(15); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 65, Padding = new Padding(24, 8, 8, 8), FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Kaydet", DialogResult = DialogResult.OK, Width = 110, Height = 36 };
        var cancel = new Button { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Width = 110, Height = 36 };
        ForeColor = MainForm.Ink;
        BackColor = MainForm.Surface;
        buttons.BackColor = MainForm.Canvas;
        save.FlatStyle = cancel.FlatStyle = FlatStyle.Flat;
        save.FlatAppearance.BorderSize = cancel.FlatAppearance.BorderSize = 0;
        save.BackColor = MainForm.Blue;
        cancel.BackColor = MainForm.Side;
        save.ForeColor = cancel.ForeColor = Color.White;
        fields.Controls.Add(new Label { Text = title, Font = MainForm.Face(22, true), AutoSize = true });
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); AcceptButton = save; CancelButton = cancel;
        Controls.Add(fields); Controls.Add(buttons);
    }
    private T Field<T>(string label, T control) where T : Control
    {
        fields.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 8, 0, 5) });
        control.BackColor = MainForm.Surface; control.ForeColor = MainForm.Ink;
        control.Width = 410; control.AccessibleName = label; fields.Controls.Add(control); return control;
    }
    public TextBox TextField(string label, string value) => Field(label, new TextBox { Text = value });
    public CheckBox DeleteKeyOption() => Field("Kayıtlı anahtar", new CheckBox
    {
        Text = "Kaydettiğim anahtarı sil", AutoSize = true, ForeColor = MainForm.Red
    });
    public CheckBox CheckField(string label, bool value) => Field("Üye durumu", new CheckBox { Checked = value, Text = label });
    public NumericUpDown NumberField(string label, decimal value, decimal min, decimal max, int decimals = 0) =>
        Field(label, new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = decimals, Value = Math.Clamp(value, min, max) });
    public DateTimePicker DateField(string label) => Field(label, new DateTimePicker { Format = DateTimePickerFormat.Short });
    public ComboBox ChoiceField(string label, IEnumerable<Choice> values) => Field(label,
        new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(Choice.Label), DataSource = values.ToList() });
    public static int Chosen(ComboBox combo) => (combo.SelectedItem as Choice)?.Id ?? throw new InvalidOperationException("Seçim için uygun kayıt bulunamadı.");
}
