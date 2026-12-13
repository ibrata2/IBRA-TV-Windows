using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

internal sealed class Entry
{
    public string name { get; set; }
    public string category { get; set; }
    public string about { get; set; }
    public string version { get; set; }
    public string icon { get; set; }
    public string source { get; set; }
    public bool apk { get; set; }
    public string notes { get; set; }
}

internal sealed class Store : Form
{
    private static readonly Color Background = Color.FromArgb(19, 22, 29);
    private static readonly Color Surface = Color.FromArgb(32, 37, 47);
    private static readonly Color Accent = Color.FromArgb(166, 32, 48);
    private readonly List<Entry> entries;
    private readonly TextBox search = new TextBox();
    private readonly ComboBox categories = new ComboBox();
    private readonly ListBox results = new ListBox();
    private readonly PictureBox logo = new PictureBox();
    private readonly Label heading = new Label();
    private readonly Label status = new Label();
    private readonly RichTextBox details = new RichTextBox();
    private readonly Button windows = new Button();
    private readonly Button source = new Button();
    private readonly Button web = new Button();
    private readonly Button back = new Button { Text = "رجوع للتفاصيل", Dock = DockStyle.Top, Height = 40, Visible = false, ForeColor = Color.Black };
    private readonly Panel content = new Panel { Dock = DockStyle.Fill };
    private readonly ElementHost playerHost = new ElementHost { Dock = DockStyle.Fill, Visible = false };
    private readonly WebView2 player = new WebView2();
    private CoreWebView2Environment browserEnvironment;
    private bool openingPlayer;

    [STAThread]
    private static int Main(string[] args)
    {
        List<Entry> catalog;
        using (var stream = typeof(Store).Assembly.GetManifestResourceStream("apps.json"))
        using (var reader = new StreamReader(stream))
            catalog = new JavaScriptSerializer().Deserialize<List<Entry>>(reader.ReadToEnd());

        if (args.Contains("--check"))
            return catalog.Count == 58 && catalog.Count(x => x.apk) == 41 &&
                catalog.All(x => !String.IsNullOrWhiteSpace(x.name) && ValidUrl(x.icon) && ValidUrl(x.source)) ? 0 : 1;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var form = new Store(catalog))
        {
            if (args.Contains("--smoke"))
            {
                var timer = new Timer { Interval = 700 };
                var passed = false;
                timer.Tick += delegate
                {
                    timer.Stop();
                    searchTest(form);
                    passed = form.results.Items.Count == 1 && form.windows.Enabled && form.web.Enabled;
                    form.Close();
                };
                timer.Start();
                Application.Run(form);
                timer.Dispose();
                return passed ? 0 : 1;
            }
            Application.Run(form);
        }
        return 0;
    }

    private static void searchTest(Store form)
    {
        form.search.Text = "Stremio";
    }

    private Store(List<Entry> catalog)
    {
        entries = catalog;
        Text = "IBRA TV Windows | تطبيقات التلفزيون";
        Font = new Font("Segoe UI", 11);
        BackColor = Background;
        ForeColor = Color.WhiteSmoke;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 490);
        ClientSize = new Size(1000, 650);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var title = new Label { Text = "IBRA TV", Dock = DockStyle.Fill, Font = new Font(Font.FontFamily, 25, FontStyle.Bold) };
        layout.Controls.Add(title, 0, 0);
        var count = new Label { Text = catalog.Count + " تطبيق تلفزيون", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
        layout.Controls.Add(count, 1, 0);
        search.Dock = DockStyle.Fill;
        search.RightToLeft = RightToLeft.Yes;
        search.AccessibleName = "بحث باسم التطبيق أو وصفه";
        search.BackColor = Surface;
        search.ForeColor = Color.White;
        layout.Controls.Add(search, 0, 1);
        categories.Dock = DockStyle.Fill;
        categories.DropDownStyle = ComboBoxStyle.DropDownList;
        categories.BackColor = Surface;
        categories.ForeColor = Color.White;
        categories.RightToLeft = RightToLeft.Yes;
        categories.Items.Add("كل التصنيفات");
        categories.Items.AddRange(entries.Select(x => x.category).Distinct().OrderBy(x => x).Cast<object>().ToArray());
        categories.SelectedIndex = 0;
        layout.Controls.Add(categories, 1, 1);

        results.Dock = DockStyle.Fill;
        results.BackColor = Surface;
        results.ForeColor = Color.White;
        results.DisplayMember = "name";
        results.RightToLeft = RightToLeft.Yes;
        results.IntegralHeight = false;
        layout.Controls.Add(results, 1, 2);

        var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(14), BackColor = Surface };
        foreach (int height in new[] { 76, 50, 56 })
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        content.Controls.Add(card);
        content.Controls.Add(playerHost);
        playerHost.Child = player;
        layout.Controls.Add(content, 0, 2);
        logo.Dock = DockStyle.Fill;
        logo.SizeMode = PictureBoxSizeMode.Zoom;
        logo.ErrorImage = null;
        card.Controls.Add(logo);
        heading.Dock = DockStyle.Fill;
        heading.TextAlign = ContentAlignment.MiddleRight;
        heading.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        card.Controls.Add(heading);
        status.Dock = DockStyle.Fill;
        status.RightToLeft = RightToLeft.Yes;
        status.ForeColor = Color.FromArgb(245, 188, 167);
        card.Controls.Add(status);
        details.Dock = DockStyle.Fill;
        details.RightToLeft = RightToLeft.Yes;
        details.ReadOnly = true;
        details.BorderStyle = BorderStyle.None;
        details.BackColor = Surface;
        details.ForeColor = Color.WhiteSmoke;
        card.Controls.Add(details);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        card.Controls.Add(actions);
        AddAction(actions, windows, "تحميل ويندوز الرسمي", delegate { Open(WindowsUrl(Current)); });
        AddAction(actions, web, "فتح المشغّل هنا", delegate { ShowPlayer(WebUrl(Current)); });
        AddAction(actions, source, "رابط المصدر", delegate { if (Current != null) Open(Current.source); });
        content.Controls.Add(back);
        back.BringToFront();
        back.Click += delegate { HidePlayer(); back.Hide(); };
        playerHost.VisibleChanged += delegate { back.Visible = playerHost.Visible; };
        FormClosed += delegate { player.Dispose(); };

        search.TextChanged += delegate { Filter(); };
        categories.SelectedIndexChanged += delegate { Filter(); };
        results.SelectedIndexChanged += delegate { ShowEntry(); };
        Filter();
    }

    private Entry Current { get { return results.SelectedItem as Entry; } }

    private static void AddAction(FlowLayoutPanel parent, Button button, string title, EventHandler click)
    {
        button.Text = title;
        button.AutoSize = true;
        button.MinimumSize = new Size(0, 37);
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Accent;
        button.ForeColor = Color.White;
        button.Click += click;
        parent.Controls.Add(button);
    }

    private void Filter()
    {
        var query = search.Text.Trim();
        var category = categories.SelectedItem as string;
        results.BeginUpdate();
        results.Items.Clear();
        foreach (var entry in entries.Where(entry =>
            (categories.SelectedIndex == 0 || entry.category == category) &&
            (entry.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
             (entry.about ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)))
            results.Items.Add(entry);
        if (results.Items.Count > 0)
            results.SelectedIndex = 0;
        results.EndUpdate();
        ShowEntry();
    }

    private void ShowEntry()
    {
        HidePlayer();
        var entry = Current;
        logo.CancelAsync();
        logo.Image = null;
        heading.Text = entry == null ? "ماكو نتائج" : entry.name;
        details.Text = entry == null ? "" : entry.about + Environment.NewLine + Environment.NewLine +
            "التصنيف: " + entry.category + Environment.NewLine +
            (String.IsNullOrWhiteSpace(entry.version) ? "" : "الإصدار في كتالوج أندرويد: " + entry.version + Environment.NewLine) +
            (entry.notes ?? "");
        windows.Enabled = WindowsUrl(entry) != null;
        web.Enabled = WebUrl(entry) != null;
        windows.Visible = windows.Enabled;
        web.Visible = web.Enabled;
        source.Enabled = entry != null && ValidUrl(entry.source);
        source.Text = entry != null && entry.apk ? "مصدر نسخة أندرويد" : "صفحة المصدر";
        status.Text = entry == null ? "" : web.Enabled ? "المشغّل الرسمي يفتح داخل هذه النافذة." :
            windows.Enabled ? "نسخة ويندوز رسمية متوفرة. تفتح منفصلة بعد تثبيتها." :
            "التشغيل داخل البرنامج غير متاح لهذا التطبيق.";
        if (entry != null && ValidUrl(entry.icon))
            logo.LoadAsync(entry.icon);
    }

    private static string WindowsUrl(Entry entry)
    {
        if (entry == null) return null;
        if (entry.name == "Kodi TV") return "https://kodi.tv/download/windows/";
        if (entry.name == "Stremio") return "https://www.stremio.com/downloads";
        return null;
    }

    private static string WebUrl(Entry entry)
    {
        if (entry == null) return null;
        if (entry.name == "Stremio") return "https://web.stremio.com/";
        if (entry.name == "1001 TV") return "https://1001.tv/";
        return null;
    }

    private async void ShowPlayer(string url)
    {
        if (!ValidUrl(url) || openingPlayer) return;
        var selection = Current;
        openingPlayer = true;
        status.Text = "جاري فتح المشغّل…";
        try
        {
            if (browserEnvironment == null)
            {
                var dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IBRA-TV-Windows", "WebView");
                browserEnvironment = await CoreWebView2Environment.CreateAsync(null, dataPath);
            }
            if (IsDisposed) return;
            await player.EnsureCoreWebView2Async(browserEnvironment);
            if (IsDisposed || Current != selection) return;
            player.CoreWebView2.Navigate(url);
            playerHost.BringToFront();
            playerHost.Show();
            back.BringToFront();
        }
        catch (Exception)
        {
            if (!IsDisposed && Current == selection)
                status.Text = "تعذّر تشغيل نافذة الويب. تحقق من تثبيت Microsoft Edge WebView2 Runtime.";
        }
        finally
        {
            openingPlayer = false;
        }
    }

    private void HidePlayer()
    {
        if (!playerHost.Visible) return;
        if (player.CoreWebView2 != null) player.CoreWebView2.Navigate("about:blank");
        playerHost.Hide();
    }

    private static bool ValidUrl(string value)
    {
        Uri uri;
        return Uri.TryCreate(value, UriKind.Absolute, out uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }

    private void Open(string url)
    {
        if (!ValidUrl(url)) return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, "تعذّر فتح الرابط في المتصفح.", Text);
        }
    }
}
