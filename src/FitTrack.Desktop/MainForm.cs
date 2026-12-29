using System.Globalization;
using FitTrack.Application;
using FitTrack.Data;
using FitTrack.Domain;

namespace FitTrack.Desktop;

public sealed class MainForm : Form
{
    private readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly Label status = new() { AutoSize = true, Text = "Bir mod seçip bağlanın.", Padding = new Padding(8) };
    private readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Color.FromArgb(245, 247, 251) };
    private readonly FlowLayoutPanel tools = new() { Dock = DockStyle.Top, Height = 58, AutoSize = true, WrapContents = true };
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AutoGenerateColumns = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        RowHeadersVisible = false
    };
    private readonly TextBox search = new() { Width = 220, PlaceholderText = "Ad soyad veya telefon", AccessibleName = "Üye ara" };
    private readonly TextBox analysis = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    private readonly Label heading = new() { Dock = DockStyle.Top, Height = 58, Font = new Font("Segoe UI", 22, FontStyle.Bold) };
    private GymService? service;
    private string page = "Genel Bakış";
    private List<Member> members = [];
    private List<Membership> memberships = [];
    private List<Package> packages = [];
    private bool busy;
    private string? geminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    private string geminiModel = GeminiAssistant.ResolveModel();

    public MainForm()
    {
        Text = "FitTrack AI — Spor Salonu Yönetimi";
        Size = new Size(1280, 820); MinimumSize = new Size(1050, 700);
        Font = new Font("Segoe UI", 10); StartPosition = FormStartPosition.CenterScreen;
        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 215, AutoScroll = true,
            Padding = new Padding(16, 28, 16, 16),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.FromArgb(22, 34, 55)
        };
        sidebar.Controls.Add(new Label { Text = "FitTrack AI", ForeColor = Color.White, Width = 180, Height = 65, Font = new Font("Segoe UI", 17, FontStyle.Bold) });
        foreach (string title in new[] { "Genel Bakış", "Üyeler", "Paketler", "Üyelikler", "Ödemeler", "Giriş / Çıkış", "Yapay Zekâ Asistanı", "PDF Raporu" })
        {
            string target = title;
            var button = Button(title, () => NavigateAsync(target));
            button.Padding = Padding.Empty; button.AutoSize = false; button.Width = 180; button.Height = 48; button.Margin = new Padding(0, 3, 0, 3);
            sidebar.Controls.Add(button);
        }
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 58), Padding = new Padding(20, 10, 10, 5), BackColor = Color.White };
        mode.Items.AddRange(new object[] { "Standard", "Demo" }); mode.SelectedIndex = 1;
        mode.SelectedIndexChanged += (_, _) =>
        {
            service = null;
            grid.DataSource = null;
            status.Text = "Seçilen moda bağlanın.";
            ShowPage();
        };
        var connect = Button("Bağlan / Mod değiştir", ConnectAsync);
        top.Controls.Add(mode); top.Controls.Add(connect); top.Controls.Add(status);
        Shown += (_, _) => connect.PerformClick();
        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(content); body.Controls.Add(top); Controls.Add(body); Controls.Add(sidebar);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(231, 236, 244);
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.Black;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Padding = new Padding(4, 5, 4, 5);
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(231, 236, 244);
        grid.ColumnHeadersHeight = 42; grid.RowTemplate.Height = 36;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(215, 233, 246); grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        ShowPage();
    }

    private Button Button(string text, Func<Task> action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 36,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(27, 105, 144),
            ForeColor = Color.White,
            Padding = new Padding(9, 5, 9, 5),
            Margin = new Padding(0, 0, 8, 8),
            AccessibleName = text
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += async (_, _) =>
        {
            if (busy) return;
            busy = true;
            mode.Enabled = false;
            try { await action(); }
            catch (Exception ex)
            {
                string message = ex is ArgumentException or InvalidOperationException ? ex.Message : "İşlem tamamlanamadı. Veritabanı bağlantısını ve seçili kaydı kontrol edin.";
                MessageBox.Show(this, message, "FitTrack AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { busy = false; mode.Enabled = true; }
        };
        return button;
    }
    private GymService Service => service ?? throw new InvalidOperationException("Önce bir veritabanı moduna bağlanın.");
    private async Task ConnectAsync()
    {
        status.Text = "PostgreSQL bağlantısı hazırlanıyor…";
        var selected = mode.SelectedIndex == 1 ? AppMode.Demo : AppMode.Standard;
        var candidate = new GymService(selected);
        try
        {
            await LocalDatabase.PrepareAsync(selected);
            await candidate.InitializeAsync();
        }
        catch
        {
            status.Text = "Bağlantı kurulamadı. Docker Desktop'ı kontrol edin.";
            throw;
        }
        service = candidate;
        status.Text = candidate.Mode == AppMode.Demo ? "Demo • Sentetik veriler" : "Standard • İşletme verileri";
        search.Clear();
        ShowPage();
        await RefreshAsync();
    }
    private async Task NavigateAsync(string target)
    {
        page = target; ShowPage(); if (service != null) await RefreshAsync();
    }
    private void ShowPage()
    {
        foreach (Control child in content.Controls.Cast<Control>().ToArray())
            if (child != grid && child != analysis && child != tools && child != heading) child.Dispose();
        foreach (Control child in tools.Controls.Cast<Control>().ToArray())
            if (child != search) child.Dispose();
        content.Controls.Clear(); tools.Controls.Clear(); heading.Text = page;
        tools.Enabled = service != null;
        if (page == "Yapay Zekâ Asistanı")
        {
            analysis.Text = "Gemini'ye yalnızca Genel Bakış ekranındaki altı toplam gönderilir. Analiz için anahtarınızı açılan pencerede girin. Anahtar yalnızca bu oturumda kullanılır.";
            tools.Controls.Add(Button("Gemini ayarları", () => { ConfigureGemini(); return Task.CompletedTask; }));
            content.Controls.Add(analysis); tools.Controls.Add(Button("Anonim verileri analiz et", AnalyzeAsync));
        }
        else if (page == "PDF Raporu")
        {
            content.Controls.Add(new Label { Text = "Seçili modun güncel işletme özetini PDF olarak kaydedin.", Dock = DockStyle.Fill });
            tools.Controls.Add(Button("PDF kaydet", ExportAsync));
        }
        else if (page != "Genel Bakış") content.Controls.Add(grid);
        tools.Controls.Add(Button("Yenile", RefreshAsync));
        switch (page)
        {
            case "Üyeler":
                tools.Controls.Add(search); tools.Controls.Add(Button("Ara", RefreshAsync));
                tools.Controls.Add(Button("Üye ekle", () => EditMemberAsync(false)));
                tools.Controls.Add(Button("Düzenle", () => EditMemberAsync(true)));
                tools.Controls.Add(Button("Aktif / Pasif", ToggleMemberAsync)); tools.Controls.Add(Button("Arşivle", ArchiveAsync)); break;
            case "Paketler":
                tools.Controls.Add(Button("Paket ekle", () => EditPackageAsync(false)));
                tools.Controls.Add(Button("Düzenle", () => EditPackageAsync(true))); break;
            case "Üyelikler":
                tools.Controls.Add(Button("Üyelik başlat", StartAsync));
                tools.Controls.Add(Button("Üyeliği yenile", async () => { await Service.RenewAsync(SelectedId()); await RefreshAsync(); }));
                tools.Controls.Add(Button("Üyeliği iptal et", async () => { if (Confirm("Üyelik iptal edilsin mi? Borç ve geçmiş korunur.")) { await Service.ChangeMembershipAsync(SelectedId(), true); await RefreshAsync(); } }));
                tools.Controls.Add(Button("Dondur / Devam et", async () => { await Service.ChangeMembershipAsync(SelectedId(), false); await RefreshAsync(); })); break;
            case "Ödemeler": tools.Controls.Add(Button("Tahsilat", PayAsync)); break;
            case "Giriş / Çıkış":
                tools.Controls.Add(Button("Giriş kaydet", () => VisitAsync(true)));
                tools.Controls.Add(Button("Çıkış kaydet", () => VisitAsync(false))); break;
        }
        content.Controls.Add(tools); content.Controls.Add(heading);
    }
    private int SelectedId() => grid.CurrentRow?.Cells["Id"].Value is int id ? id : throw new InvalidOperationException("Önce bir kayıt seçin.");
    private bool Confirm(string message) => MessageBox.Show(this, message, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private async Task RefreshAsync()
    {
        var current = Service;
        grid.DataSource = null;
        members = await current.MembersAsync(); packages = await current.PackagesAsync(); memberships = await current.MembershipsAsync();
        var payments = await current.PaymentsAsync();
        switch (page)
        {
            case "Genel Bakış":
                var dashboard = await current.DashboardAsync(); ShowPage();
                var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
                foreach (var metric in new[] { ("Toplam üye", dashboard.TotalMembers.ToString()), ("Aktif üyelik", dashboard.ActiveMemberships.ToString()),
                    ("7 günde bitecek", dashboard.ExpiringSoon.ToString()), ("Toplam tahsilat", Money(dashboard.Revenue)),
                    ("Kalan borç", Money(dashboard.Debt)), ("Bugünkü ziyaret", dashboard.DailyVisits.ToString()) })
                {
                    var card = new Panel { Width = 280, Height = 150, Margin = new Padding(0, 0, 18, 18), Padding = new Padding(20), BackColor = Color.White };
                    card.Controls.Add(new Label { Text = metric.Item2, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(27, 105, 144) });
                    card.Controls.Add(new Label { Text = metric.Item1, Dock = DockStyle.Top, Height = 35, ForeColor = Color.DimGray }); cards.Controls.Add(card);
                }
                content.Controls.Add(cards); cards.BringToFront(); break;
            case "Üyeler": grid.DataSource = (await current.MembersAsync(search.Text.Trim())).Select(x => new { x.Id, AdSoyad = x.FullName, Telefon = x.Phone, Durum = x.IsActive ? "Aktif" : "Pasif" }).ToList(); break;
            case "Paketler": grid.DataSource = packages.Select(x => new { x.Id, Paket = x.Name, Gün = x.Days, Fiyat = x.Price }).ToList(); break;
            case "Üyelikler":
                grid.DataSource = memberships.Select(x => new
                {
                    x.Id,
                    Üye = x.Member.FullName,
                    Paket = x.Package.Name,
                    Başlangıç = x.StartDate,
                    Bitiş = x.EndDate,
                    Ücret = x.Fee,
                    Borç = x.Fee - payments.Where(p => p.MembershipId == x.Id).Sum(p => p.Amount),
                    Durum = MembershipStatus(x)
                }).ToList(); break;
            case "Ödemeler": grid.DataSource = payments.Select(x => new { x.Id, Üye = x.Membership.Member.FullName, Üyelik = x.MembershipId, Tutar = x.Amount, Tarih = x.PaidAt.ToLocalTime() }).ToList(); break;
            case "Giriş / Çıkış": grid.DataSource = (await current.VisitsAsync()).Select(x => new { x.Id, Üye = x.Member.FullName, Giriş = x.EnteredAt.ToLocalTime(), Çıkış = x.ExitedAt?.ToLocalTime(), Durum = x.ExitedAt == null ? "İçeride" : "Çıktı" }).ToList(); break;
        }
        if (grid.Columns["AdSoyad"] is { } nameColumn) nameColumn.HeaderText = "Ad soyad";
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (column.ValueType != typeof(decimal)) continue;
            column.HeaderText += " (TL)";
            column.DefaultCellStyle.Format = "N2";
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        if (grid.Columns["Id"] is { } idColumn) idColumn.Visible = false;
    }
    private static string MembershipStatus(Membership x)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (x.IsCancelled) return "İptal";
        if (x.Member.IsDeleted) return "Arşivlendi";
        if (!x.Member.IsActive) return "Üye pasif";
        if (x.FrozenOn != null) return "Donduruldu";
        if (x.EndDate < today) return "Süresi doldu";
        if (x.StartDate > today) return "Planlandı";
        return "Geçerli";
    }
    private static string Money(decimal value) => value.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL";
    private async Task EditMemberAsync(bool edit)
    {
        _ = Service;
        var id = edit ? SelectedId() : 0;
        var item = edit ? members.Single(x => x.Id == id) : new Member();
        using var dialog = new EntryDialog(edit ? "Üye düzenle" : "Üye ekle");
        var name = dialog.TextField("Ad soyad", item.FullName); var phone = dialog.TextField("Telefon", item.Phone);
        var active = dialog.CheckField("Aktif", item.IsActive);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Service.SaveMemberAsync(item.Id, name.Text, phone.Text, active.Checked); await RefreshAsync();
    }
    private async Task ToggleMemberAsync()
    {
        int id = SelectedId();
        var member = members.Single(x => x.Id == id);
        await Service.SaveMemberAsync(member.Id, member.FullName, member.Phone, !member.IsActive); await RefreshAsync();
    }
    private async Task ArchiveAsync()
    {
        int id = SelectedId(); if (!Confirm("Üye arşivlensin mi? Üyelik, ödeme ve ziyaret geçmişi korunur.")) return;
        await Service.ArchiveMemberAsync(id); await RefreshAsync();
    }
    private async Task EditPackageAsync(bool edit)
    {
        _ = Service;
        var id = edit ? SelectedId() : 0;
        var item = edit ? packages.Single(x => x.Id == id) : new Package { Days = 30 };
        using var dialog = new EntryDialog(edit ? "Paket düzenle" : "Paket ekle");
        var name = dialog.TextField("Paket adı", item.Name); var days = dialog.NumberField("Süre (gün)", item.Days, 1, 3650);
        var price = dialog.NumberField("Fiyat (TL)", item.Price, 0, 99999999, 2);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Service.SavePackageAsync(item.Id, name.Text, (int)days.Value, price.Value); await RefreshAsync();
    }
    private async Task StartAsync()
    {
        _ = Service;
        using var dialog = new EntryDialog("Üyelik başlat");
        var member = dialog.ChoiceField("Üye", members.Where(x => x.IsActive).Select(x => new Choice(x.Id, x.FullName)));
        var package = dialog.ChoiceField("Paket", packages.Select(x => new Choice(x.Id, $"{x.Name} • {Money(x.Price)}")));
        var date = dialog.DateField("Başlangıç tarihi");
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Service.StartMembershipAsync(EntryDialog.Chosen(member), EntryDialog.Chosen(package), DateOnly.FromDateTime(date.Value)); await RefreshAsync();
    }
    private async Task PayAsync()
    {
        var payments = await Service.PaymentsAsync();
        using var dialog = new EntryDialog("Tahsilat");
        var choices = memberships.Select(x => (Item: x, Debt: x.Fee - payments.Where(p => p.MembershipId == x.Id).Sum(p => p.Amount))).Where(x => x.Debt > 0);
        var membership = dialog.ChoiceField("Üyelik / Kalan borç", choices.Select(x => new Choice(x.Item.Id, $"#{x.Item.Id} {x.Item.Member.FullName} • {Money(x.Debt)}")));
        var amount = dialog.NumberField("Tutar (TL)", 1, 0.01m, 99999999, 2);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Service.PayAsync(EntryDialog.Chosen(membership), amount.Value); await RefreshAsync();
    }
    private async Task VisitAsync(bool enter)
    {
        using var dialog = new EntryDialog(enter ? "Giriş kaydet" : "Çıkış kaydet");
        var available = await Service.MembersAsync(includeDeleted: !enter);
        var member = dialog.ChoiceField("Üye", available.Select(x => new Choice(x.Id, x.FullName)));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (enter) await Service.CheckInAsync(EntryDialog.Chosen(member)); else await Service.CheckOutAsync(EntryDialog.Chosen(member));
        await RefreshAsync();
    }
    private bool ConfigureGemini()
    {
        using var dialog = new EntryDialog("Gemini ayarları");
        var key = dialog.TextField("API anahtarı • Yalnızca bu oturum için", "");
        key.UseSystemPasswordChar = true;
        if (!string.IsNullOrWhiteSpace(geminiKey)) key.PlaceholderText = "Boş bırakırsanız mevcut anahtar kullanılır";
        var model = dialog.TextField("Model", geminiModel);
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        var value = string.IsNullOrWhiteSpace(key.Text) ? geminiKey : key.Text.Trim();
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(model.Text))
            throw new InvalidOperationException("API anahtarını ve modeli girin.");
        geminiModel = GeminiAssistant.ResolveModel(model.Text);
        geminiKey = value;
        return true;
    }

    private async Task AnalyzeAsync()
    {
        if (string.IsNullOrWhiteSpace(geminiKey) && !ConfigureGemini()) return;
        Dashboard totals;
        try { totals = await Service.DashboardAsync(); }
        catch
        {
            analysis.Text = "İşletme özeti hazırlanamadı. Analiz başlatılmadı.";
            return;
        }
        using var cancellation = new CancellationTokenSource();
        // The normal button handler ignores clicks while an operation is busy.
        using var cancel = new Button { Text = "Analizi iptal et", AutoSize = true, Height = 40 };
        cancel.Click += (_, _) =>
        {
            cancel.Enabled = false;
            cancellation.Cancel();
        };
        tools.Controls.Add(cancel);
        try
        {
            analysis.Text = "Gemini yanıtı bekleniyor…";
            analysis.Text = await new GeminiAssistant().AnalyzeAsync(totals, geminiKey, geminiModel, cancellation.Token);
        }
        catch (Exception error)
        {
            analysis.Text = GeminiAssistant.ErrorMessage(error, cancellation.Token);
        }
    }
    private async Task ExportAsync()
    {
        var totals = await Service.DashboardAsync();
        using var save = new SaveFileDialog { Filter = "PDF dosyası|*.pdf", FileName = $"FitTrack-{Service.Mode}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf" };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        PdfReport.Save(save.FileName, totals, Service.Mode.ToString()); status.Text = $"{Service.Mode} • PDF kaydedildi";
    }
}
