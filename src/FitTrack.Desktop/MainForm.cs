using System.Globalization;
using FitTrack.Application;
using FitTrack.Data;
using FitTrack.Domain;

namespace FitTrack.Desktop;

public sealed partial class MainForm : Form
{
    private readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly Label status = new() { AutoSize = true, Text = "Bir mod seçip bağlanın.", Padding = new Padding(8) };
    private readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Canvas };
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
    private readonly TextBox search = new() { Width = 190, Margin = new Padding(0, 7, 8, 0), PlaceholderText = "Ad soyad veya telefon", AccessibleName = "Üye ara" };
    private readonly RichTextBox analysis = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, DetectUrls = false, BorderStyle = BorderStyle.None, BackColor = Color.White };
    private readonly Label heading = new() { Dock = DockStyle.Top, Height = 58, Font = Display(34) };
    private GymService? service;
    private string page = "Genel Bakış";
    private List<Member> members = [];
    private List<Membership> memberships = [];
    private List<Package> packages = [];
    private bool busy;
    private readonly GeminiKeyStore keyStore;
    private readonly GeminiAssistant assistant;
    private string? geminiKey;
    private bool keyUnreadable;
    private bool savedKey;
    private readonly Label keyStatus = new() { AutoSize = true, ForeColor = Teal, Padding = new Padding(6, 9, 6, 6) };
    private string geminiModel = GeminiAssistant.ResolveModel();

    public MainForm() : this(GeminiKeyStore.DefaultPath, new GeminiAssistant()) { }

    internal MainForm(string keyPath, GeminiAssistant assistant)
    {
        keyStore = new GeminiKeyStore(keyPath);
        this.assistant = assistant;
        LoadKey();
        Icon = BrandIcon;
        Text = "FitTrack AI — Spor Salonu Yönetimi";
        Size = new Size(1280, 820); MinimumSize = new Size(1050, 700);
        ForeColor = Ink; Font = Face(15); StartPosition = FormStartPosition.CenterScreen;
        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 226, AutoScroll = false,
            Padding = new Padding(12, 18, 12, 12),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Side
        };
        var brand = new Panel { Width = 202, Height = 78, Margin = Padding.Empty };
        brand.Controls.Add(new PictureBox { Image = Logo, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(4, 2, 54, 54) });
        brand.Controls.Add(new Label { Text = "FitTrack AI", ForeColor = Color.White, Bounds = new Rectangle(62, 11, 140, 42), Font = Display(25) });
        sidebar.Controls.Add(brand);
        string icons = "\uE80F\uE716\uE7B8\uE77B\uE8C7\uE823\uE945\uE8A5";
        foreach (string title in new[] { "Genel Bakış", "Üyeler", "Paketler", "Üyelikler", "Ödemeler", "Giriş / Çıkış", "Yapay Zekâ Asistanı", "PDF Raporu" })
        {
            string target = title;
            var button = Button(title, () => NavigateAsync(target));
            button.FlatAppearance.BorderSize = 0;
            button.AutoSize = false;
            button.Size = new Size(202, 44);
            button.Margin = new Padding(0, 3, 0, 3);
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(43, 0, 0, 0);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 56, 100);
            string icon = icons[navigation.Count].ToString();
            navigation.Add(button);
            button.Paint += (_, e) =>
            {
                if (page == title) e.Graphics.FillRectangle(Brushes.Gold, 0, 5, 4, 38);
                DrawIcon(e.Graphics, icon, new Rectangle(10, 0, 32, button.Height), button.ForeColor);
            };
            sidebar.Controls.Add(button);
        }
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 58), Padding = new Padding(20, 10, 10, 5), BackColor = Color.White };
        var connect = Button("Bağlan / Mod değiştir", ConnectAsync);
        var theme = new Button { Width = 170, Height = 40, Text = "Gece modu", ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(12, 16, 0, 0) };
        theme.FlatAppearance.BorderColor = Color.SlateGray;
        sidebar.Controls.Add(theme);
        void PinTheme() => theme.Margin = new Padding(12, Math.Max(12, sidebar.ClientSize.Height - 564), 0, 0);
        sidebar.Resize += (_, _) => PinTheme();
        PinTheme();
        theme.Click += (_, _) =>
        {
            if (busy) return;
            dark = !dark;
            theme.Text = dark ? "Gündüz modu" : "Gece modu";
            sidebar.BackColor = Side;
            ForeColor = mode.ForeColor = search.ForeColor = analysis.ForeColor = Ink;
            top.BackColor = mode.BackColor = search.BackColor = analysis.BackColor = Surface;
            content.BackColor = Canvas;
            if (service == null) status.BackColor = Color.White;
            status.ForeColor = Color.FromArgb(22, 27, 54);
            connect.BackColor = Blue;
            ApplyGridColors();
            keyStatus.ForeColor = keyUnreadable ? Red : Teal;
            string? response = lastAnalysis;
            ShowPage();
            if (page == "Yapay Zekâ Asistanı" && response != null) RenderAnalysis(response);
            if (service != null && page == "Genel Bakış") tools.Controls.OfType<Button>().First(b => b.Text == "Yenile").PerformClick();
        };
        mode.Items.AddRange(new object[] { "Standard", "Demo" }); mode.SelectedIndex = 1;
        mode.SelectedIndexChanged += (_, _) =>
        {
            lastAnalysis = null;
            service = null;
            status.BackColor = Color.White;
            status.ForeColor = Color.FromArgb(22, 27, 54);
            grid.DataSource = null;
            status.Text = "Seçilen moda bağlanın.";
            ShowPage();
        };
        mode.Margin = new Padding(0, 5, 12, 0);
        status.Margin = new Padding(10, 0, 0, 6);
        top.Controls.Add(mode); top.Controls.Add(connect); top.Controls.Add(status);
        Shown += (_, _) => connect.PerformClick();
        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(content); body.Controls.Add(top); Controls.Add(body); Controls.Add(sidebar);
        StyleGrid();
        ShowPage();
    }

    private Button Button(string text, Func<Task> action)
    {
        var button = new RoundedButton
        {
            Cursor = Cursors.Hand,
            Text = text,
            AutoSize = true,
            Height = 36,
            FlatStyle = FlatStyle.Flat,
            BackColor = text switch
            {
                "Üye ekle" or "Paket ekle" or "Üyelik başlat" or "Tahsilat" or "Giriş kaydet" or "PDF kaydet" or "Anonim verileri analiz et" or "Bağlan / Mod değiştir" => Blue,
                _ => Surface
            },
            ForeColor = Color.White,
            Padding = new Padding(10, 5, 10, 5),
            Margin = new Padding(0, 0, 8, 8),
            AccessibleName = text
        };
        if (button.BackColor == Surface)
            button.ForeColor = text is "Arşivle" or "Üyeliği iptal et" ? Red : Ink;
        button.FlatAppearance.BorderColor = Line;
        button.FlatAppearance.BorderSize = button.BackColor == Surface ? 1 : 0;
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
        status.BackColor = selected == AppMode.Demo ? Color.PapayaWhip : Color.FromArgb(213, 247, 240);
        status.Text = candidate.Mode == AppMode.Demo ? "Demo • Sentetik veriler" : "Standard • İşletme verileri";
        search.Clear();
        ShowPage();
        await RefreshAsync();
    }
    private async Task NavigateAsync(string target)
    {
        if (page != target) lastAnalysis = null;
        page = target; ShowPage(); if (service != null) await RefreshAsync();
    }
    private void ShowPage()
    {
        foreach (var item in navigation)
        {
            item.BackColor = item.Text == page ? Blue : item.Parent!.BackColor;
            item.ForeColor = item.Text == page ? Color.White : Color.FromArgb(184, 193, 209);
        }
        analysis.Parent = null;
        heading.Parent = null;
        tools.Parent = null;
        foreach (Control child in content.Controls.Cast<Control>().ToArray())
            if (child != grid && child != analysis && child != tools && child != heading) child.Dispose();
        foreach (Control child in tools.Controls.Cast<Control>().ToArray())
            if (child != search && child != keyStatus) child.Dispose();
        content.Controls.Clear(); tools.Controls.Clear(); heading.Text = page == "Genel Bakış" ? $"Bugün, {DateTime.Today:dd.MM.yyyy}" : page;
        tools.Enabled = service != null;
        if (page == "Yapay Zekâ Asistanı")
        {
            RenderAnalysis("## İşletme analizi\nGemini ile üyelik, tahsilat ve ziyaret eğilimlerini değerlendirin.\n\n### Veri gizliliği\n- Yalnızca Genel Bakış ekranındaki altı toplam gönderilir.\n- Üye adları ve telefonlar paylaşılmaz.\n- Kaydettiğiniz anahtar Windows hesabınızla şifrelenir.");
            tools.Controls.Add(Button("Gemini ayarları", () => { ConfigureGemini(); return Task.CompletedTask; }));
            content.Controls.Add(ReadingPanel("GEMINI    /    ANONİM ANALİZ", analysis)); tools.Controls.Add(Button("Anonim verileri analiz et", AnalyzeAsync));
        }
        else if (page == "PDF Raporu")
        {
            content.Controls.Add(ReadingPanel("PDF    /    İŞLETME ÖZETİ", new Label
            {
                Dock = DockStyle.Fill, Font = Face(17),
                Text = "Üyelik ve finans özeti\n\n•  Toplam üye, aktif üyelik ve yaklaşan bitişler\n•  Toplam tahsilat ve kalan borç\n•  Bugünkü ziyaret sayısı\n\nSeçili modun güncel verilerini dışa aktarmak için PDF kaydet’i seçin."
            }));
            tools.Controls.Add(Button("PDF kaydet", ExportAsync));
        }
        else if (page != "Genel Bakış") content.Controls.Add(grid);
        if (page == "Genel Bakış") tools.Controls.Add(Button("Üye ekle", () => EditMemberAsync(false)));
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
        if (page == "Yapay Zekâ Asistanı") tools.Controls.Add(keyStatus);
        if (page == "Genel Bakış")
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 58 };
            tools.Dock = DockStyle.Right;
            tools.WrapContents = false;
            heading.Dock = DockStyle.Fill;
            header.Controls.Add(heading);
            header.Controls.Add(tools);
            content.Controls.Add(header);
        }
        else
        {
            tools.Dock = DockStyle.Top;
            tools.WrapContents = true;
            heading.Dock = DockStyle.Top;
            content.Controls.Add(tools);
            content.Controls.Add(heading);
        }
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
                var cards = DashboardView(dashboard, payments, await current.RecentVisitDaysAsync());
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
            column.MinimumWidth = column.Name == "Durum" ? 136 : 94;
            if (column.Name == "Üye") column.FillWeight = 145;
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
    private void LoadKey()
    {
        keyUnreadable = false;
        try { geminiKey = keyStore.Load(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            keyUnreadable = true;
            geminiKey = null;
        }
        savedKey = geminiKey != null;
        if (!keyUnreadable) geminiKey ??= Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        keyStatus.ForeColor = keyUnreadable ? Color.Maroon : Teal;
        keyStatus.Text = keyUnreadable ? "Kayıt okunamadı • Anahtarı yenileyin" :
            savedKey ? "●  Anahtar kayıtlı" :
            string.IsNullOrWhiteSpace(geminiKey) ? "Anahtar gerekli" : "●  Ortam anahtarı etkin";
    }

    private bool ConfigureGemini()
    {
        LoadKey();
        using var dialog = new EntryDialog("Gemini ayarları");
        dialog.Height = 510;
        var key = dialog.TextField("API anahtarı • Windows hesabınızla korunur", "");
        key.UseSystemPasswordChar = true;
        key.PlaceholderText = keyUnreadable ? "Kayıt okunamadı. Yeni anahtar girin" :
            savedKey ? "Değiştirmek için yeni anahtar girin" :
            string.IsNullOrWhiteSpace(geminiKey) ? "Anahtarınızı bir kez girin" : "Boş bırakılırsa ortam anahtarı kullanılır";
        var model = dialog.TextField("Model • Bu oturum", geminiModel);
        var remove = savedKey || keyUnreadable ? dialog.DeleteKeyOption() : null;
        if (remove != null)
            remove.CheckedChanged += (_, _) => key.Enabled = model.Enabled = !remove.Checked;
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        if (remove?.Checked == true)
        {
            if (!Confirm("Demo ve Standard için kayıtlı anahtar silinsin mi? Varsa ortam anahtarı etkin kalır.")) return false;
            try { keyStore.Delete(); }
            catch { throw new InvalidOperationException("Kayıtlı anahtar silinemedi."); }
            LoadKey();
            return false;
        }
        var selection = GeminiAssistant.ResolveModel(model.Text);
        var value = key.Text.Trim();
        if (value.Length == 0 && string.IsNullOrWhiteSpace(geminiKey))
            throw new InvalidOperationException("API anahtarınızı girin.");
        if (value.Length > 0)
        {
            if (value.Any(c => c < 33 || c > 126))
                throw new InvalidOperationException("Anahtarın biçimini kontrol edin.");
            try { keyStore.Save(value); }
            catch { throw new InvalidOperationException("Anahtar Windows hesabınıza kaydedilemedi."); }
            LoadKey();
            if (!savedKey) throw new InvalidOperationException("Anahtar kaydı doğrulanamadı.");
        }
        geminiModel = selection;
        return true;
    }

    private string? lastAnalysis;
    private async Task AnalyzeAsync()
    {
        LoadKey();
        if (string.IsNullOrWhiteSpace(geminiKey) && !ConfigureGemini()) return;
        lastAnalysis = null;
        using var progress = new ProgressBar
        {
            Dock = DockStyle.Top, Height = 6, Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 25, AccessibleName = "Analiz sürüyor"
        };
        analysis.Parent!.Controls.Add(progress);
        progress.BringToFront();
        analysis.Text = "İşletme özeti hazırlanıyor…";
        Dashboard totals;
        try { totals = await Service.DashboardAsync(); }
        catch
        {
            analysis.Text = "İşletme özeti hazırlanamadı. Analiz başlatılmadı.";
            return;
        }
        using var cancellation = new CancellationTokenSource();
        // The normal button handler ignores clicks while an operation is busy.
        using var cancel = new Button { Text = "Analizi iptal et", AutoSize = true, MinimumSize = new Size(135, 40), FlatStyle = FlatStyle.Flat, BackColor = Side, ForeColor = Color.White };
        cancel.Click += (_, _) =>
        {
            cancel.Enabled = false;
            cancellation.Cancel();
        };
        tools.Controls.Add(cancel);
        try
        {
            analysis.Text = "Gemini yanıtı bekleniyor…";
            RenderAnalysis(lastAnalysis = await assistant.AnalyzeAsync(totals, geminiKey, geminiModel, cancellation.Token));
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
