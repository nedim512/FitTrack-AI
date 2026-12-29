using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitTrack.Data;
using FitTrack.Domain;

namespace FitTrack.Desktop;

public sealed class MainForm : XtraForm
{
    private readonly ComboBoxEdit mode = new();
    private readonly LabelControl status = new() { Text = "Veritabanını bağlamak için Bağlan düğmesini kullanın." };
    private readonly GridControl grid = new() { Dock = DockStyle.Fill };
    private readonly GridView view;
    private readonly TextEdit name = new() { Width = 240 };
    private readonly SpinEdit minutes = new() { Width = 90 };
    private ActivityService? service;

    public MainForm()
    {
        Text = "FitTrack AI • Aktivite Takibi";
        Width = 1100; Height = 720; MinimumSize = new Size(850, 550);
        StartPosition = FormStartPosition.CenterScreen;
        mode.Properties.Items.AddRange(new object[] { "Standard", "Demo" });
        mode.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        mode.SelectedIndex = 0;
        minutes.Properties.MinValue = 1; minutes.Properties.MaxValue = 1440; minutes.Value = 30;
        view = new GridView(grid); grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.FocusedRowChanged += (_, _) =>
        {
            if (view.GetFocusedRow() is Activity item) { name.Text = item.Name; minutes.Value = item.Minutes; }
        };
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(12) };
        header.Controls.Add(new LabelControl { Text = "FitTrack AI", Font = new Font("Segoe UI", 18, FontStyle.Bold), AutoSizeMode = LabelAutoSizeMode.Default });
        header.Controls.Add(mode);
        AddButton(header, "Bağlan", ConnectAsync);
        AddButton(header, "Aktiviteler", ReloadAsync);
        AddButton(header, "AI Danışman", () => { XtraMessageBox.Show(this, "AI entegrasyonu henüz yapılandırılmadı.", "Geliştirme durumu"); return Task.CompletedTask; });
        var editor = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(12) };
        editor.Controls.Add(new LabelControl { Text = "Aktivite" }); editor.Controls.Add(name);
        editor.Controls.Add(new LabelControl { Text = "Dakika" }); editor.Controls.Add(minutes);
        AddButton(editor, "Ekle", () => SaveAsync(0));
        AddButton(editor, "Güncelle", () => SaveAsync(SelectedId()));
        AddButton(editor, "Sil", DeleteAsync);
        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(10) };
        footer.Controls.Add(status);
        Controls.Add(grid); Controls.Add(editor); Controls.Add(footer); Controls.Add(header);
    }

    private void AddButton(Control parent, string title, Func<Task> action)
    {
        var button = new SimpleButton { Text = title, AutoSize = true };
        button.Click += async (_, _) =>
        {
            button.Enabled = false;
            try { await action(); }
            catch (Exception ex)
            {
                var message = ex is ArgumentException or InvalidOperationException ? ex.Message : "Veritabanı işlemi başarısız. PostgreSQL hizmetini ve bağlantı ayarlarını kontrol edin.";
                XtraMessageBox.Show(this, message, "İşlem tamamlanamadı");
            }
            finally { button.Enabled = true; }
        };
        parent.Controls.Add(button);
    }

    private async Task ConnectAsync()
    {
        service = null; grid.DataSource = null;
        var candidate = new ActivityService(mode.SelectedIndex == 1 ? AppMode.Demo : AppMode.Standard);
        await candidate.InitializeAsync();
        service = candidate;
        mode.Enabled = false;
        status.Text = mode.SelectedIndex == 1 ? "Demo • Sentetik veriler • fittrack_demo" : "Standard • fittrack_standard";
        await ReloadAsync();
    }

    private ActivityService Service => service ?? throw new InvalidOperationException("Önce veritabanına bağlanın.");
    private int SelectedId() => (view.GetFocusedRow() as Activity)?.Id ?? throw new InvalidOperationException("Bir aktivite seçin.");
    private async Task ReloadAsync()
    {
        grid.DataSource = await Service.ListAsync();
        view.Columns[nameof(Activity.Profile)].Visible = false;
        view.Columns[nameof(Activity.ProfileId)].Visible = false;
        view.Columns[nameof(Activity.Id)].Visible = false;
        view.Columns[nameof(Activity.Date)].Caption = "Tarih";
        view.Columns[nameof(Activity.Name)].Caption = "Aktivite";
        view.Columns[nameof(Activity.Minutes)].Caption = "Süre (dakika)";
    }
    private async Task SaveAsync(int id) { await Service.SaveAsync(id, name.Text, (int)minutes.Value); await ReloadAsync(); }
    private async Task DeleteAsync()
    {
        int id = SelectedId();
        if (XtraMessageBox.Show(this, "Seçilen aktivite silinsin mi?", "Silme onayı", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        await Service.DeleteAsync(id); await ReloadAsync();
    }
}
