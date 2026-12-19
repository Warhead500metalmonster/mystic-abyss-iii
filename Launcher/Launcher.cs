// Mystic Abyss III başlatıcısı: GitHub'daki son sürümü denetler, indirir, doğrular, kurar ve oyunu açar.
// Windows'la gelen derleyiciyle derlenir (Launcher/build.ps1). Oyuncunun kayıtları AppData'dadır, güncelleme onlara dokunmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("Mystic Abyss III Launcher")]
[assembly: AssemblyProduct("Mystic Abyss III")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Cfg
{
    public const string REPO = "@REPO@", GAME = "MysticAbyssIII", ZIP = "MysticAbyssIII.zip", SELF = "MysticAbyssLauncher.exe";
    public static string Api = "https://api.github.com/repos/" + REPO + "/releases/latest", DownloadPrefix = "https://github.com/" + REPO + "/releases/download/";
    public static string Root = AppDomain.CurrentDomain.BaseDirectory;
    public static string GameDir { get { return Path.Combine(Root, GAME); } }
    public static string GameExe { get { return Path.Combine(GameDir, GAME + ".exe"); } }
    public static string Local()
    {
        try { string f = Path.Combine(GameDir, "version.txt"); return File.Exists(GameExe) && File.Exists(f) ? File.ReadAllText(f).Trim() : File.Exists(GameExe) ? "0.0.0" : null; } catch { return null; }
    }
}

class Asset { public string Url, Sha; public long Size; }
class Release { public string Version = "", Notes = ""; public Asset Game, Launcher; }

static class Net
{
    class Client : WebClient { protected override WebRequest GetWebRequest(Uri u) { var r = (HttpWebRequest)base.GetWebRequest(u); r.UserAgent = "MysticAbyssLauncher"; r.Timeout = 15000; r.ReadWriteTimeout = 30000; return r; } }

    public static Release Latest()
    {
        string json; using (var c = new Client()) { c.Encoding = System.Text.Encoding.UTF8; json = c.DownloadString(Cfg.Api); }
        var d = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(json);
        var r = new Release { Version = ((string)d["tag_name"]).TrimStart('v', 'V'), Notes = (d["body"] as string ?? "").Replace("\r", "") };
        foreach (Dictionary<string, object> a in (object[])d["assets"])
        {
            string n = (string)a["name"], dg = a.ContainsKey("digest") ? a["digest"] as string : null; var s = new Asset { Url = (string)a["browser_download_url"], Size = Convert.ToInt64(a["size"]), Sha = dg != null && dg.StartsWith("sha256:") ? dg.Substring(7).ToLowerInvariant() : null };
            if (n == Cfg.ZIP) r.Game = s; else if (n == Cfg.SELF) r.Launcher = s;
        }
        return r;
    }

    public static void Download(Asset a, string to, Action<long, long> progress, Func<bool> cancel)
    {
        if (!a.Url.StartsWith(Cfg.DownloadPrefix, StringComparison.OrdinalIgnoreCase)) throw new Exception("Beklenmeyen indirme adresi.");
        if (string.IsNullOrEmpty(a.Sha)) throw new Exception("Sürümün doğrulama özeti yok, güvenlik için kurulmadı.");
        var q = (HttpWebRequest)WebRequest.Create(a.Url); q.UserAgent = "MysticAbyssLauncher"; q.Timeout = 20000; q.ReadWriteTimeout = 30000;
        using (var p = q.GetResponse()) using (var s = p.GetResponseStream()) using (var f = File.Create(to)) using (var h = SHA256.Create())
        {
            var b = new byte[1 << 17]; long done = 0; int n;
            while ((n = s.Read(b, 0, b.Length)) > 0) { if (cancel()) throw new OperationCanceledException(); f.Write(b, 0, n); h.TransformBlock(b, 0, n, null, 0); done += n; progress(done, a.Size); }
            h.TransformFinalBlock(b, 0, 0);
            if (Hex(h.Hash) != a.Sha) throw new Exception("İndirilen dosya bozuk (doğrulama tutmadı). Yeniden dene.");
        }
    }
    public static string Hex(byte[] h) { return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant(); }
    public static string HashOf(string f) { using (var h = SHA256.Create()) using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Hex(h.ComputeHash(s)); }
}

static class Install
{
    // kapanmış ama Windows'ta izi kalmış işlemler açık sayılmaz
    public static bool Running() { foreach (var p in Process.GetProcessesByName(Cfg.GAME)) { try { if (!p.HasExited) return true; } catch { return true; } } return false; }

    // zip -> yan klasöre aç -> eskiyle yer değiştir; bir şey ters giderse eski sürüm geri gelir
    public static void Run(string zip, string version, Action<long, long> progress)
    {
        string nw = Cfg.GameDir + ".yeni", old = Cfg.GameDir + ".eski"; Wipe(nw); Directory.CreateDirectory(nw); string full = Path.GetFullPath(nw) + Path.DirectorySeparatorChar;
        using (var z = ZipFile.OpenRead(zip))
        {
            long tot = 0, done = 0; foreach (var e in z.Entries) tot += e.Length;
            foreach (var e in z.Entries)
            {
                string t = Path.GetFullPath(Path.Combine(nw, e.FullName)); if (!t.StartsWith(full, StringComparison.OrdinalIgnoreCase)) throw new Exception("Pakette geçersiz dosya yolu var.");
                if (e.Name == "") { Directory.CreateDirectory(t); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(t)); e.ExtractToFile(t, true); done += e.Length; progress(done, tot);
            }
        }
        if (!File.Exists(Path.Combine(nw, Cfg.GAME + ".exe"))) throw new Exception("Pakette oyun dosyası yok.");
        File.WriteAllText(Path.Combine(nw, "version.txt"), version);
        if (Running()) throw new Exception("Oyun açık. Kapatıp yeniden dene.");
        Wipe(old); bool had = Directory.Exists(Cfg.GameDir);
        if (had) Directory.Move(Cfg.GameDir, old);
        try { Directory.Move(nw, Cfg.GameDir); } catch { if (had) Directory.Move(old, Cfg.GameDir); throw; }
        try { Wipe(old); } catch { }
    }
    static void Wipe(string d) { if (Directory.Exists(d)) Directory.Delete(d, true); }

    public static bool SelfUpdate(Asset a)
    {
        string me = Application.ExecutablePath; if (a == null || a.Sha == null || Net.HashOf(me) == a.Sha) return false;
        string nw = me + ".yeni", old = me + ".eski"; Net.Download(a, nw, delegate { }, delegate { return false; }); if (File.Exists(old)) File.Delete(old); File.Move(me, old);
        try { File.Move(nw, me); } catch { File.Move(old, me); throw; }
        return true;
    }
}

class Btn : Control
{
    public bool Main; bool hot; public Font F;
    public Btn() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; Cursor = Cursors.Hand; TabStop = true; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var r = new Rectangle(0, 0, Width - 1, Height - 1); Color a = Main ? Color.FromArgb(122, 52, 34) : Color.FromArgb(48, 38, 34); if (hot && Enabled) a = ControlPaint.Light(a, 0.35f); if (!Enabled) a = Color.FromArgb(40, 36, 36);
        using (var b = new LinearGradientBrush(r, a, ControlPaint.Dark(a, 0.15f), 90f)) g.FillRectangle(b, r); using (var p = new Pen(Enabled ? Color.FromArgb(Focused ? 235 : 165, 130, 72) : Color.FromArgb(80, 70, 60), Focused ? 2 : 1)) g.DrawRectangle(p, r);
        TextRenderer.DrawText(g, Text, F ?? Font, r, Enabled ? Color.FromArgb(242, 226, 190) : Color.FromArgb(130, 122, 112), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class Win : Form
{
    [DllImport("user32.dll")] static extern bool ReleaseCapture(); [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    readonly Image bg; readonly PrivateFontCollection pf = new PrivateFontCollection(); readonly Font fTitle, fSub, fText, fBtn; IntPtr fontMem;
    readonly Btn play = new Btn { Main = true }, upd = new Btn(), min = new Btn(), close = new Btn(); Release rel; string status = "Sürüm denetleniyor...", notes = ""; double prog = -1; bool busy; volatile bool cancel;
    public Win()
    {
        Text = "Mystic Abyss III"; FormBorderStyle = FormBorderStyle.None; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(900, 520); StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; BackColor = Color.FromArgb(10, 8, 14);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        var asm = Assembly.GetExecutingAssembly(); bg = Image.FromStream(asm.GetManifestResourceStream("menu.png"));
        using (var s = asm.GetManifestResourceStream("title.ttf")) { var b = new byte[s.Length]; s.Read(b, 0, b.Length); fontMem = Marshal.AllocCoTaskMem(b.Length); Marshal.Copy(b, 0, fontMem, b.Length); pf.AddMemoryFont(fontMem, b.Length); }
        fTitle = new Font(pf.Families[0], 46, GraphicsUnit.Pixel); fSub = new Font(pf.Families[0], 16, GraphicsUnit.Pixel); fText = new Font("Segoe UI", 14, GraphicsUnit.Pixel); fBtn = new Font(pf.Families[0], 24, GraphicsUnit.Pixel);
        play.SetBounds(650, 422, 220, 62); play.F = fBtn; play.Text = "OYNA"; play.Click += delegate { Play(); }; upd.SetBounds(650, 376, 220, 36); upd.F = fSub; upd.Visible = false; upd.Click += delegate { if (busy) cancel = true; else StartUpdate(); };
        min.SetBounds(820, 12, 30, 26); min.Text = "_"; min.F = fText; min.Click += delegate { WindowState = FormWindowState.Minimized; }; close.SetBounds(856, 12, 30, 26); close.Text = "×"; close.F = fText; close.Click += delegate { Close(); };
        Controls.AddRange(new Control[] { play, upd, min, close }); play.Enabled = false;
        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } };
        Shown += delegate { Check(); }; FormClosing += (s, e) => { if (busy) { cancel = true; e.Cancel = true; } };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; float k = Math.Max(Width / (float)bg.Width, Height / (float)bg.Height); g.DrawImage(bg, (Width - bg.Width * k) / 2, (Height - bg.Height * k) / 2, bg.Width * k, bg.Height * k);
        using (var b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(40, 8, 4, 16), Color.FromArgb(165, 8, 5, 12), 90f)) g.FillRectangle(b, ClientRectangle);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.DrawString("MYSTIC ABYSS III", fTitle, Brushes.Black, 33, 35); using (var b = new SolidBrush(Color.FromArgb(242, 224, 178))) g.DrawString("MYSTIC ABYSS III", fTitle, b, 30, 31); using (var b = new SolidBrush(Color.FromArgb(198, 172, 240))) g.DrawString("AETHELGARD  ·  ÜÇÜNCÜ KİTAP", fSub, b, 35, 92);
        if (notes != "") { var r = new Rectangle(34, 140, 560, 220); using (var b = new SolidBrush(Color.FromArgb(150, 10, 8, 14))) g.FillRectangle(b, r); using (var p = new Pen(Color.FromArgb(110, 88, 52))) g.DrawRectangle(p, r); using (var b = new SolidBrush(Color.FromArgb(226, 190, 112))) g.DrawString("Sürüm " + rel.Version + " yenilikleri", fSub, b, 46, 150); using (var b = new SolidBrush(Color.FromArgb(222, 214, 200))) g.DrawString(notes, fText, b, new RectangleF(46, 180, 536, 172)); }
        using (var b = new SolidBrush(Color.FromArgb(226, 218, 204))) g.DrawString(status, fText, b, new RectangleF(34, 424, 590, 40));
        if (prog >= 0) { g.FillRectangle(Brushes.Black, 34, 468, 590, 14); using (var b = new LinearGradientBrush(new Rectangle(34, 468, 590, 14), Color.FromArgb(150, 80, 220), Color.FromArgb(226, 160, 80), 0f)) g.FillRectangle(b, 34, 468, (float)(590 * Math.Min(1, prog)), 14); } using (var p = new Pen(Color.FromArgb(150, 120, 70))) { if (prog >= 0) g.DrawRectangle(p, 34, 468, 590, 14); g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
        string lv = Cfg.Local(); using (var b = new SolidBrush(Color.FromArgb(150, 142, 132))) g.DrawString(lv == null ? "Oyun kurulu değil" : "Kurulu sürüm: " + lv, fText, b, 34, 492);
    }

    void Ui(Action a) { if (IsDisposed) return; try { BeginInvoke(a); } catch (InvalidOperationException) { } }
    void Say(string s, double p) { Ui(delegate { status = s; prog = p; Invalidate(); }); }
    static Version V(string s) { Version v; return Version.TryParse(s, out v) ? v : new Version(0, 0); }

    void Check()
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                var r = Net.Latest();
                if (Install.SelfUpdate(r.Launcher)) { Process.Start(Application.ExecutablePath); Ui(delegate { Close(); }); return; }
                Ui(delegate
                {
                    rel = r; notes = r.Notes.Replace("**", "").Replace("### ", "").Replace("## ", "").Replace("- ", "•  "); string l = Cfg.Local(); bool newer = r.Game != null && (l == null || V(r.Version) > V(l));
                    play.Enabled = l != null; upd.Visible = newer; upd.Text = l == null ? "İNDİR" : "GÜNCELLE"; status = newer ? (l == null ? "Oyunu indirmeye hazır" : "Yeni sürüm var: " + r.Version) + string.Format("  ({0:0} MB)", r.Game.Size / 1048576.0) : "Oyun güncel. İyi yolculuklar!"; Invalidate();
                    if (newer && !Install.Running()) StartUpdate(); // otomatik güncelleme
                });
            }
            catch (Exception ex)
            {
                bool none = ex is WebException && ((WebException)ex).Response is HttpWebResponse && ((HttpWebResponse)((WebException)ex).Response).StatusCode == HttpStatusCode.NotFound;
                Ui(delegate { play.Enabled = Cfg.Local() != null; status = (none ? "Henüz yayınlanmış sürüm yok." : "Güncelleme denetlenemedi (internet yok mu?).") + (play.Enabled ? " Kurulu sürümle oynayabilirsin." : ""); Invalidate(); });
            }
        });
    }

    void StartUpdate()
    {
        if (busy || rel == null || rel.Game == null) return; busy = true; cancel = false; play.Enabled = false; upd.Visible = true; upd.Text = "İPTAL"; var a = rel.Game; string v = rel.Version, tmp = Path.Combine(Cfg.Root, Cfg.ZIP + ".indiriliyor");
        new Thread(delegate()
        {
            string err = null; var sw = Stopwatch.StartNew(); long last = -999;
            try
            {
                if (Install.Running()) throw new Exception("Oyun açık. Kapatıp yeniden dene.");
                Net.Download(a, tmp, (d, t) => { if (sw.ElapsedMilliseconds - last < 80 && d < t) return; last = sw.ElapsedMilliseconds; double sp = d / 1048576.0 / Math.Max(0.1, sw.Elapsed.TotalSeconds); Say(string.Format("İndiriliyor: {0:0.0} / {1:0.0} MB   ({2:0.0} MB/sn)", d / 1048576.0, t / 1048576.0, sp), d / (double)Math.Max(1, t)); }, delegate { return cancel; });
                Ui(delegate { upd.Visible = false; }); last = -999; Install.Run(tmp, v, (d, t) => { if (sw.ElapsedMilliseconds - last < 80 && d < t) return; last = sw.ElapsedMilliseconds; Say("Kuruluyor...", d / (double)Math.Max(1, t)); });
            }
            catch (OperationCanceledException) { err = "İndirme iptal edildi."; }
            catch (Exception ex) { err = "Güncellenemedi: " + ex.Message; }
            try { File.Delete(tmp); } catch { }
            Ui(delegate { busy = false; prog = -1; play.Enabled = Cfg.Local() != null; upd.Visible = err != null; upd.Text = Cfg.Local() == null ? "İNDİR" : "GÜNCELLE"; status = err ?? "Sürüm " + v + " kuruldu. Oynamaya hazır!"; Invalidate(); if (cancel && err != null && !Visible) Close(); });
        }) { IsBackground = true }.Start();
    }

    void Play()
    {
        if (busy || !File.Exists(Cfg.GameExe)) return;
        try { Process.Start(new ProcessStartInfo(Cfg.GameExe) { WorkingDirectory = Cfg.GameDir, UseShellExecute = false }); Close(); } catch (Exception ex) { status = "Oyun açılamadı: " + ex.Message; Invalidate(); }
    }
}

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread]
    static int Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; try { string o = Application.ExecutablePath + ".eski"; if (File.Exists(o)) File.Delete(o); } catch { }
        // geliştirme testi: yalnız bu bilgisayardaki sahte sunucu kabul edilir
        foreach (var a in args) if (a.StartsWith("--test=http://localhost:")) { Cfg.Api = a.Substring(7) + "/latest"; Cfg.DownloadPrefix = a.Substring(7) + "/"; }
        if (Array.IndexOf(args, "--sessiz") >= 0) // penceresiz test
        {
            string log = Path.Combine(Cfg.Root, "launcher_test.txt");
            try { var r = Net.Latest(); string l = Cfg.Local(), tmp = Path.Combine(Cfg.Root, "t.zip"); Version a, b; bool nw = l == null || Version.TryParse(r.Version, out a) && Version.TryParse(l, out b) && a > b; if (nw) { Net.Download(r.Game, tmp, delegate { }, delegate { return false; }); Install.Run(tmp, r.Version, delegate { }); File.Delete(tmp); } File.AppendAllText(log, (nw ? "kuruldu " : "guncel ") + l + " -> " + Cfg.Local() + "\r\n"); return 0; }
            catch (Exception ex) { File.AppendAllText(log, "HATA " + ex.Message + " | kurulu " + Cfg.Local() + "\r\n"); return 1; }
        }
        bool first; using (new Mutex(true, "MysticAbyssLauncher", out first)) { if (!first) return 0; SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Win()); }
        return 0;
    }
}
