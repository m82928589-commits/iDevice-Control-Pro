using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Drawing;
using System.Windows.Forms;

namespace iDeviceControlPro;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly Label connection = Value();
    private readonly Label ip = Value();
    private readonly Label adapter = Value();
    private readonly Label gateway = Value();
    private readonly Label internet = Value();
    private readonly Label deviceCount = Value();
    private readonly ListView devices = new();
    private readonly TextBox log = new();
    private readonly Button refresh;
    private readonly Button diagnose;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15000 };
    private NetworkSnapshot? snapshot;
    private bool diagnosing;

    private static readonly Color Bg = Color.FromArgb(13, 18, 30);
    private static readonly Color Panel = Color.FromArgb(23, 31, 48);
    private static readonly Color Panel2 = Color.FromArgb(32, 43, 64);
    private static readonly Color Blue = Color.FromArgb(91, 145, 255);
    private static readonly Color Green = Color.FromArgb(75, 205, 145);
    private static readonly Color Muted = Color.FromArgb(159, 174, 197);

    public MainForm()
    {
        Text = "iDevice Control Pro";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 650);
        Size = new Size(1100, 780);
        BackColor = Bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(22), BackColor = Bg };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill };
        header.Controls.Add(new Label { Text = "iDevice Control Pro", AutoSize = true, Font = new Font("Segoe UI", 23, FontStyle.Bold), Location = new Point(0, 0) });
        header.Controls.Add(new Label { Text = "WLAN-Dashboard für iPhone und iPad · Windows 10/11", AutoSize = true, ForeColor = Muted, Location = new Point(2, 43) });
        var version = new Label { Text = "VERSION 1.1", AutoSize = true, ForeColor = Blue, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        header.Controls.Add(version);
        header.Resize += (_, _) => version.Location = new Point(header.ClientSize.Width - version.Width, 10);
        root.Controls.Add(header, 0, 0);

        var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, Padding = new Padding(14, 10, 14, 10), BackColor = Panel, Margin = new Padding(0, 0, 0, 12) };
        for (int i = 0; i < 6; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6));
        AddMetric(metrics, "VERBINDUNG", connection);
        AddMetric(metrics, "PC-IP", ip);
        AddMetric(metrics, "NETZWERK", adapter);
        AddMetric(metrics, "ROUTER", gateway);
        AddMetric(metrics, "INTERNET", internet);
        AddMetric(metrics, "GERÄTE", deviceCount);
        root.Controls.Add(metrics, 0, 1);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
        root.Controls.Add(main, 0, 2);

        var devicePanel = new Panel { Dock = DockStyle.Fill, BackColor = Panel, Padding = new Padding(15), Margin = new Padding(0, 0, 12, 12) };
        devicePanel.Controls.Add(Heading("Geräte im lokalen Netzwerk", 0, 0));
        devicePanel.Controls.Add(Body("Zeigt Geräte, die Windows bereits kennt. iPhone/iPad werden nicht garantiert erkannt.", 0, 32, 500));
        devices.Dock = DockStyle.Fill;
        devices.Top = 78;
        devices.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        devices.View = View.Details;
        devices.FullRowSelect = true;
        devices.BorderStyle = BorderStyle.None;
        devices.BackColor = Panel;
        devices.ForeColor = Color.White;
        devices.Columns.Add("IP-Adresse", 145);
        devices.Columns.Add("Hardwareadresse", 185);
        devices.Columns.Add("Status", 110);
        devicePanel.Controls.Add(devices);
        main.Controls.Add(devicePanel, 0, 0);

        var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16), AutoScroll = true, BackColor = Panel, Margin = new Padding(0, 0, 0, 12) };
        tools.Controls.Add(Heading("Verbindung & Werkzeuge"));
        refresh = MakeButton("Netzwerk aktualisieren", Blue);
        refresh.Click += async (_, _) => await RefreshAsync();
        diagnose = MakeButton("Verbindung testen", Panel2);
        diagnose.Click += async (_, _) => await DiagnoseAsync();
        var copy = MakeButton("PC-IP kopieren", Panel2);
        copy.Click += (_, _) => CopyIp();
        var wifi = MakeButton("WLAN-Einstellungen öffnen", Panel2);
        wifi.Click += (_, _) => Open("ms-settings:network-wifi");
        var network = MakeButton("Netzwerkstatus öffnen", Panel2);
        network.Click += (_, _) => Open("ms-settings:network-status");
        var airplay = MakeButton("AirPlay-Anleitung anzeigen", Panel2);
        airplay.Click += (_, _) => ShowAirPlay();
        tools.Controls.AddRange([refresh, diagnose, copy, wifi, network, airplay]);
        main.Controls.Add(tools, 1, 0);

        var logPanel = new Panel { Dock = DockStyle.Fill, BackColor = Panel, Padding = new Padding(15), Margin = new Padding(0, 0, 12, 0) };
        logPanel.Controls.Add(Heading("Diagnoseprotokoll", 0, 0));
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.BackColor = Color.FromArgb(17, 23, 36);
        log.ForeColor = Muted;
        log.BorderStyle = BorderStyle.None;
        log.Font = new Font("Consolas", 9);
        log.Dock = DockStyle.Fill;
        log.Top = 32;
        logPanel.Controls.Add(log);
        main.Controls.Add(logPanel, 0, 1);

        var info = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16), AutoScroll = true, BackColor = Panel };
        info.Controls.Add(Heading("Was ohne App auf dem Apple-Gerät möglich ist"));
        info.Controls.Add(Body("• Netzwerkdiagnose auf diesem PC\n• Lokale Windows-Geräteliste\n• Anleitung zur AirPlay-Bildschirmübertragung\n\nFür Spiegelung brauchst du einen AirPlay-Empfänger auf Windows. Vollständige Maus-/Tastatursteuerung ohne App und ohne Apple-Freigabe wird von iOS/iPadOS nicht angeboten.", 0, 0, 380));
        info.Controls.Add(new Label { Text = "Privatsphäre: kein aktiver Netzwerkscan; nur lokale Windows-Nachbartabelle.", ForeColor = Green, AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(0, 10, 0, 0) });
        main.Controls.Add(info, 1, 1);

        timer.Tick += async (_, _) => await RefreshAsync();
        Shown += async (_, _) => { WriteLog("Programm gestartet."); await RefreshAsync(); timer.Start(); };
        FormClosed += (_, _) => timer.Dispose();
    }

    private static Label Value() => new() { Text = "—", AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold), MaximumSize = new Size(140, 0) };
    private static void AddMetric(TableLayoutPanel p, string name, Label value)
    {
        int col = p.Controls.Count;
        var cell = new Panel { Dock = DockStyle.Fill };
        cell.Controls.Add(new Label { Text = name, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(0, 5) });
        value.Location = new Point(0, 32);
        cell.Controls.Add(value);
        p.Controls.Add(cell, col, 0);
    }
    private Label Heading(string text, int x = 0, int y = 0) => new() { Text = text, AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(x, y) };
    private Label Body(string text, int x, int y, int width) => new() { Text = text, AutoSize = true, ForeColor = Muted, MaximumSize = new Size(width, 0), Location = new Point(x, y) };
    private Button MakeButton(string text, Color color)
    {
        var b = new Button { Text = text, Width = 260, Height = 39, BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 0, 0, 8) };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private async Task RefreshAsync()
    {
        refresh.Enabled = false;
        try
        {
            snapshot = await Task.Run(NetworkSnapshot.Read);
            connection.Text = snapshot.Connected ? "Aktiv" : "Offline";
            connection.ForeColor = snapshot.Connected ? Green : Color.Orange;
            ip.Text = snapshot.Ip ?? "—";
            adapter.Text = Trim(snapshot.Adapter ?? "Nicht erkannt", 17);
            gateway.Text = snapshot.Gateway ?? "—";
            internet.Text = "Nicht getestet";
            deviceCount.Text = snapshot.Neighbors.Count.ToString();
            devices.BeginUpdate();
            devices.Items.Clear();
            foreach (var n in snapshot.Neighbors)
            {
                var item = new ListViewItem(n.Ip);
                item.SubItems.Add(n.Mac ?? "Unbekannt");
                item.SubItems.Add(n.State);
                devices.Items.Add(item);
            }
            devices.EndUpdate();
            WriteLog($"Netzwerk aktualisiert: {snapshot.Adapter ?? "kein Adapter"}, {snapshot.Neighbors.Count} lokale Einträge.");
        }
        catch (Exception ex) { WriteLog("Aktualisierungsfehler: " + ex.Message); connection.Text = "Fehler"; }
        finally { refresh.Enabled = true; }
    }

    private async Task DiagnoseAsync()
    {
        if (diagnosing) return;
        diagnosing = true;
        diagnose.Enabled = false;
        diagnose.Text = "Teste Verbindung …";
        try
        {
            var result = await Task.Run(() => NetworkDiagnostics.Run(snapshot));
            internet.Text = result.InternetOk ? "Erreichbar" : "Nicht erreichbar";
            internet.ForeColor = result.InternetOk ? Green : Color.Orange;
            foreach (var line in result.Lines) WriteLog(line);
            MessageBox.Show(string.Join(Environment.NewLine, result.Lines), "Netzwerkdiagnose", MessageBoxButtons.OK, result.InternetOk ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex) { WriteLog("Diagnosefehler: " + ex.Message); }
        finally { diagnosing = false; diagnose.Enabled = true; diagnose.Text = "Verbindung testen"; }
    }

    private void CopyIp()
    {
        if (string.IsNullOrWhiteSpace(snapshot?.Ip)) { MessageBox.Show("Keine PC-IP verfügbar."); return; }
        Clipboard.SetText(snapshot.Ip);
        WriteLog("PC-IP in Zwischenablage kopiert.");
    }
    private void WriteLog(string text) { if (!log.IsDisposed) log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}"); }
    private static string Trim(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    private static void Open(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show("Einstellungen konnten nicht geöffnet werden. " + ex.Message); }
    }
    private void ShowAirPlay()
    {
        MessageBox.Show("1. PC und iPhone/iPad im selben WLAN verbinden.\n2. Auf Windows einen vertrauenswürdigen AirPlay-Empfänger starten.\n3. Auf dem Apple-Gerät das Kontrollzentrum öffnen.\n4. „Bildschirmsynchronisierung“ wählen und den PC auswählen.\n\nWindows empfängt AirPlay nicht standardmäßig. Dieses Programm ist selbst kein AirPlay-Empfänger. Die Verbindung muss am Apple-Gerät bestätigt werden.", "AirPlay-Anleitung", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

internal sealed record Neighbor(string Ip, string? Mac, string State);
internal sealed record NetworkSnapshot(bool Connected, string? Adapter, string? Ip, string? Gateway, IReadOnlyList<Neighbor> Neighbors)
{
    public static NetworkSnapshot Read()
    {
        var found = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(n =>
            {
                var p = n.GetIPProperties();
                var a = p.UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x.Address))?.Address;
                var g = p.GatewayAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.Any.Equals(x.Address))?.Address;
                return new { Network = n, Address = a, Gateway = g };
            }).Where(x => x.Address != null).ToList();
        var selected = found.FirstOrDefault(x => x.Network.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ?? found.FirstOrDefault();
        return new NetworkSnapshot(selected != null, selected?.Network.Name, selected?.Address?.ToString(), selected?.Gateway?.ToString(), ReadNeighbors());
    }

    private static IReadOnlyList<Neighbor> ReadNeighbors()
    {
        if (!OperatingSystem.IsWindows()) return [];
        try
        {
            using var p = Process.Start(new ProcessStartInfo { FileName = "arp.exe", Arguments = "-a", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
            if (p == null) return [];
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2500);
            var list = new List<Neighbor>();
            foreach (var line in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3 || !IPAddress.TryParse(parts[0], out _) || parts[1].Length != 17 || !parts[1].Contains('-')) continue;
                list.Add(new Neighbor(parts[0], parts[1].ToUpperInvariant(), parts[2].Equals("dynamic", StringComparison.OrdinalIgnoreCase) ? "Dynamisch" : "Statisch"));
            }
            return list.OrderBy(x => x.Ip, StringComparer.Ordinal).ToList();
        }
        catch { return []; }
    }
}

internal sealed record DiagnosticResult(bool InternetOk, IReadOnlyList<string> Lines);
internal static class NetworkDiagnostics
{
    public static DiagnosticResult Run(NetworkSnapshot? s)
    {
        var lines = new List<string>();
        if (s == null || !s.Connected) return new(false, ["Kein aktiver Netzwerkadapter mit IPv4-Adresse gefunden."]);
        lines.Add($"Lokale Adresse: {s.Ip}");
        lines.Add($"Adapter: {s.Adapter}");
        if (string.IsNullOrWhiteSpace(s.Gateway)) { lines.Add("Router/Gateway: nicht erkannt."); return new(false, lines); }
        bool router = false;
        try { using var ping = new Ping(); router = ping.Send(s.Gateway, 1800)?.Status == IPStatus.Success; } catch { }
        lines.Add(router ? "Router: antwortet auf Ping." : "Router: keine Ping-Antwort (kann blockiert sein).");
        bool dns = false;
        try { var task = Dns.GetHostAddressesAsync("www.apple.com"); dns = task.Wait(TimeSpan.FromSeconds(4)) && task.Result.Length > 0; } catch { }
        lines.Add(dns ? "DNS: Namensauflösung funktioniert." : "DNS: Namensauflösung fehlgeschlagen.");
        bool online = false;
        try { using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) }; using var response = client.GetAsync("https://www.apple.com/library/test/success.html").GetAwaiter().GetResult(); online = response.IsSuccessStatusCode; } catch { }
        lines.Add(online ? "Internet: HTTPS-Verbindung erfolgreich." : "Internet: HTTPS-Test fehlgeschlagen.");
        return new(online, lines);
    }
}
