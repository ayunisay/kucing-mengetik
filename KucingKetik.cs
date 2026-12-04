// =============================================================
//  Kucing Ketik - kucing desktop yang ikut "ngapa-ngapain" kayak kamu
//   - ngetik        : tangan ikut mukul keyboard
//   - main laptop   : di Antigravity / VS Code / terminal -> pakai kacamata + laptop
//   - nonton        : di YouTube / Netflix / VLC -> makan popcorn
//   - main game     : game / emulator / layar penuh -> pegang stik
//   - musik         : Spotify sedang memutar -> pakai headphone & goyang kepala
//   - jalan-jalan   : kalau kamu diam, dia turun dari meja & jalan di bawah layar
//  Build: jalankan build.bat  (pakai csc bawaan Windows, tanpa install apa-apa)
// =============================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Kucing Ketik")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]

namespace KucingKetik
{
    // ---------------------------------------------------------
    //  WARNA KUCING  -> tambah tema baru di Palette.All
    // ---------------------------------------------------------
    class Palette
    {
        public string Name;
        public Color Body, Outline, Stripe, Belly, InnerEar, Eye;
        public bool Pupil, Stripes;
        public int Kind; // 0 = kucing, 1 = hamster, 2 = fox

        public Palette(string name, int body, int outline, int stripe, int belly, int innerEar, int eye, bool pupil, bool stripes, int kind = 0)
        {
            Name = name; Body = C(body); Outline = C(outline); Stripe = C(stripe); Kind = kind;
            Belly = C(belly); InnerEar = C(innerEar); Eye = C(eye); Pupil = pupil; Stripes = stripes;
        }

        public static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        public static readonly Palette[] All = new Palette[]
        {
            //           nama       badan     garis tepi  belang    perut     telinga   mata     pupil  belang?
            new Palette("Oren",     0xF4A259, 0x7A3E12, 0xD9772B, 0xFFE6C7, 0xF6A9A0, 0x2A2320, false, true),
            new Palette("Abu-abu",  0xA7B0BA, 0x3D4652, 0x7D8794, 0xE6EAEE, 0xF2B3B8, 0x22262B, false, true),
            new Palette("Hitam",    0x34343D, 0x0E0E12, 0x34343D, 0x4A4A55, 0xC98A92, 0xF2D24B, true,  false),
            new Palette("Putih",    0xFBF8F3, 0x7E7A75, 0xEDE5DA, 0xFFFFFF, 0xF6B6BE, 0x3A6EA5, true,  false),
            // hamster (kind 1)
            new Palette("Golden",   0xF2C38B, 0x6B4423, 0xE0A86A, 0xFFF4E6, 0xF5A3A8, 0x1E1A18, false, false, 1),
            new Palette("Putih",    0xF6F3EE, 0x7A6E66, 0xE8E2DA, 0xFFFFFF, 0xF6B6BE, 0x1E1A18, false, false, 1),
            new Palette("Abu-abu",  0xB8B2AC, 0x4A4440, 0x9A938C, 0xF2EFEA, 0xF2B3B8, 0x1A1817, false, false, 1),
            new Palette("Cokelat",  0x9B6A43, 0x3E2614, 0x7E5232, 0xF0DCC4, 0xE8A0A0, 0x1A1210, false, false, 1),
            // fox (kind 2)
            new Palette("Merah",    0xF07B2E, 0x6A2A0C, 0xD9601A, 0xFFF6EC, 0x4A2A1C, 0x2A1A10, false, false, 2),
            new Palette("Arktik",   0xF2F4F7, 0x6E7682, 0xDDE2E8, 0xFFFFFF, 0x9AA3AE, 0x2A2E35, false, false, 2),
            new Palette("Perak",    0x4A4E57, 0x15161A, 0x3A3D44, 0xE8E8EC, 0x24262B, 0xF2C14B, true,  false, 2),
            new Palette("Fennec",   0xF1D3A1, 0x7A5530, 0xE2BC80, 0xFFF6E6, 0xF3B9A0, 0x2A1A10, false, false, 2),
        };
        public static readonly string[] KindName = { "Kucing", "Hamster", "Fox" };

        // disimpan di config sebagai "Hewan/Warna" (mis. Fox/Arktik) supaya tidak geser kalau daftar diubah
        public string Key { get { return KindName[Kind] + "/" + Name; } }

        public static int Find(string v)
        {
            v = v.Trim();
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Key, v, StringComparison.OrdinalIgnoreCase)) return i;
            int n; return int.TryParse(v, out n) && n >= 0 && n < All.Length ? n : 0; // format lama (angka)
        }
    }

    // ---------------------------------------------------------
    //  DAFTAR APLIKASI -> aktivitas kucing
    //  (nama proses tanpa ".exe", huruf kecil. Bisa ditambah juga lewat
    //   menu "Edit daftar aplikasi..." tanpa build ulang)
    // ---------------------------------------------------------
    static class Apps
    {
        public static readonly string[] Browsers = {
            "chrome", "msedge", "firefox", "brave", "opera", "opera_gx", "vivaldi", "arc", "zen", "floorp", "waterfox", "yandex" };

        public static readonly string[] Laptop = {
            "antigravity", "antigravity ide", "code", "code - insiders", "cursor", "windsurf", "zed", "devenv", "idea64", "pycharm64",
            "webstorm64", "phpstorm64", "rider64", "goland64", "clion64", "studio64", "sublime_text", "notepad++",
            "windowsterminal", "wt", "cmd", "powershell", "pwsh", "claude", "githubdesktop", "postman", "heidisql",
            "dbeaver", "laragon", "figma" };

        public static readonly string[] Nonton = {
            "vlc", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "potplayer", "potplayer64", "potplayermini",
            "potplayermini64", "wmplayer", "mpv", "kmplayer", "netflix", "primevideo", "disneyplus", "video.ui", "stremio" };

        // kata di judul tab browser yang artinya lagi nonton
        public static readonly string[] VideoTitles = {
            "youtube", "netflix", "twitch", "vidio", "prime video", "disney+", "hotstar", "bilibili", "viu",
            "iqiyi", "wetv", "vimeo", "dailymotion", "crunchyroll", "nonton" };

        public static readonly string[] Game = {
            "robloxplayerbeta", "minecraft", "javaw", "valorant-win64-shipping", "league of legends", "cs2", "csgo",
            "dota2", "fortniteclient-win64-shipping", "gta5", "gta5_enhanced", "rocketleague", "eldenring",
            "genshinimpact", "yuanshen", "starrail", "zenlesszonezero", "wutheringwaves-win64-shipping", "overwatch",
            "r5apex", "tslgame", "hd-player", "dnplayer", "ldplayer", "nox", "memu", "dosbox", "retroarch", "osu!",
            "terraria", "stardew valley", "hollow_knight", "among us", "fallguys_client", "rainbowsix", "destiny2",
            "palworld-win64-shipping", "efootball", "skychildrenoflight" };

        // folder instalasi game -> otomatis dianggap game
        public static readonly string[] GamePaths = {
            "\\steamapps\\common\\", "\\epic games\\", "\\riot games\\", "\\xboxgames\\", "\\gog galaxy\\games\\",
            "\\ubisoft game launcher\\games\\", "\\hoyoplay\\games\\", "\\games\\" };

        public static readonly string[] Musik = {
            "spotify", "aimp", "foobar2000", "musicbee", "winamp", "itunes", "tidal", "deezer",
            "memusic", "musicolet", "zunemusic", "ytmdesktop", "youtube music" };

        // jendela yang tidak dianggap "game" walau layar penuh
        public static readonly string[] NotGame = {
            "explorer", "searchhost", "startmenuexperiencehost", "shellexperiencehost", "lockapp",
            "applicationframehost", "textinputhost", "kucingketik", "powerpnt", "vlc", "mpv" };

        // situs musik di browser
        public static readonly string[] MusicSites = {
            "youtube music", "soundcloud", "spotify", "joox", "deezer", "apple music", "resso", "langit musik",
            "audiomack", "bandcamp" };

        // kata di judul video YouTube yang artinya lagi dengerin lagu
        public static readonly Regex MusicWords = new Regex(
            @"\bm/?v\b|music video|official (audio|video|visualizer|lyric)|\blyrics?\b|\blirik\b|\bplaylist\b|\bmix\b|" +
            @"\blo-?fi\b|\bcover\b|\bkaraoke\b|\bremix\b|\binstrumental\b|\bost\b|\bfeat\.|\bft\.|\balbum\b|\bacoustic\b|" +
            @"\bakustik\b|\bsongs?\b|\blagu\b|\bmusic\b|\bmusik\b|\bsoundtrack\b|\btopic\b|\bnasheed\b|\bsholawat\b|\bdangdut\b|" +
            "[♪♫♬]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // judul tab browser (huruf kecil) -> apakah ini lagu?
        public static bool IsMusicTitle(string t)
        {
            foreach (string s in MusicSites) if (t.Contains(s)) return true;
            return t.Contains("youtube") && MusicWords.IsMatch(t.Replace("- youtube", ""));
        }
    }

    // ---------------------------------------------------------
    //  Level suara Windows (Core Audio peak meter): apakah ada suara yang keluar?
    // ---------------------------------------------------------
    static class AudioMeter
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }

        static IAudioMeterInformation meter;
        static DateTime opened = DateTime.MinValue;

        // 0..1, atau -1 kalau tidak bisa dibaca
        public static float Peak()
        {
            try
            {
                // buka ulang tiap 10 detik supaya ikut pindah kalau speaker/headset diganti
                if (meter == null || (DateTime.Now - opened).TotalSeconds > 10)
                {
                    meter = null;
                    opened = DateTime.Now;
                    IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return -1; // eRender, eMultimedia
                    Guid iid = typeof(IAudioMeterInformation).GUID;
                    object o;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return -1;     // CLSCTX_ALL
                    meter = (IAudioMeterInformation)o;
                }
                float p;
                if (meter.GetPeakValue(out p) != 0) { meter = null; return -1; }
                return p;
            }
            catch { meter = null; return -1; }
        }
    }

    enum Act { Ngetik = 0, Laptop = 1, Nonton = 2, Game = 3 }
    enum Walk { Jalan, Diam, Tidur, Pulang, Naik }

    // ---------------------------------------------------------
    //  PENGATURAN (disimpan di %APPDATA%\KucingKetik\settings.ini)
    // ---------------------------------------------------------
    class Settings
    {
        public int X = int.MinValue, Y = int.MinValue;
        public int Size = 1;        // 0 kecil, 1 sedang, 2 besar
        public int Theme = 0;
        public int Mode = -1;       // -1 otomatis, selain itu Act
        public int Headphone = 0;   // 0 otomatis, 1 selalu, 2 lepas
        public bool Counter = true, Mouse = true, ClickThrough = false, Walk = true;
        public long Total = 0;
        public string AppLaptop = "", AppNonton = "", AppGame = "", AppMusik = "";
        public int BreakMin = 60;   // pengingat istirahat (menit), 0 = mati
        public bool Greet = true;   // sapaan pagi / makan siang / malam
        public string LastPagi = "", LastSiang = "";
        public string Ultah = "14-12", LastUltah = ""; // tanggal ulang tahun (tgl-bln) -> topi pesta, kue & ucapan

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KucingKetik"); } }
        public static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        static string BackupPath { get { return FilePath + ".bak"; } }

        // Baca settings.ini. Kalau sedang dikunci (antivirus, dll.) dicoba ulang;
        // kalau rusak/terpotong (tidak ada baris Total=), pakai cadangan settings.ini.bak.
        public static Settings Load()
        {
            Settings s;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    if (!File.Exists(FilePath)) break;
                    if (TryParse(File.ReadAllLines(FilePath), out s)) return s;
                    break; // terbaca tapi rusak -> coba cadangan
                }
                catch (IOException) { Thread.Sleep(80); }
                catch { break; }
            }
            try { if (File.Exists(BackupPath) && TryParse(File.ReadAllLines(BackupPath), out s)) return s; } catch { }
            return Validate(new Settings());
        }

        static bool TryParse(string[] lines, out Settings s)
        {
            s = new Settings();
            bool complete = false;
            {
                foreach (string line in lines)
                {
                    if (line.StartsWith("#")) continue;
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "X": int.TryParse(v, out s.X); break;
                        case "Y": int.TryParse(v, out s.Y); break;
                        case "Size": int.TryParse(v, out s.Size); break;
                        case "Theme": s.Theme = Palette.Find(v); break;
                        case "Mode": int.TryParse(v, out s.Mode); break;
                        case "Headphone": int.TryParse(v, out s.Headphone); break;
                        case "Counter": s.Counter = v == "1"; break;
                        case "Mouse": s.Mouse = v == "1"; break;
                        case "ClickThrough": s.ClickThrough = v == "1"; break;
                        case "Walk": s.Walk = v == "1"; break;
                        case "Total": complete = long.TryParse(v, out s.Total); break;
                        case "AppLaptop": s.AppLaptop = v; break;
                        case "AppNonton": s.AppNonton = v; break;
                        case "AppGame": s.AppGame = v; break;
                        case "AppMusik": s.AppMusik = v; break;
                        case "BreakMin": int.TryParse(v, out s.BreakMin); break;
                        case "Greet": s.Greet = v == "1"; break;
                        case "LastPagi": s.LastPagi = v; break;
                        case "LastSiang": s.LastSiang = v; break;
                        case "Ultah": s.Ultah = v; break;
                        case "LastUltah": s.LastUltah = v; break;
                    }
                }
            }
            Validate(s);
            return complete;
        }

        static Settings Validate(Settings s)
        {
            if (s.Size < 0 || s.Size > 2) s.Size = 1;
            if (s.Theme < 0 || s.Theme >= Palette.All.Length) s.Theme = 0;
            if (s.Mode < -1 || s.Mode > 3) s.Mode = -1;
            if (s.Headphone < 0 || s.Headphone > 2) s.Headphone = 0;
            if (s.BreakMin < 0 || s.BreakMin > 600) s.BreakMin = 60;
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                // tulis ke file sementara dulu, baru ditukar -> file utama tidak pernah setengah jadi
                string tmp = FilePath + ".tmp";
                File.WriteAllLines(tmp, new string[] {
                    "# Pengaturan Kucing Ketik",
                    "# Tambah aplikasi sendiri di bawah: nama proses tanpa .exe, pisahkan dengan koma.",
                    "# Contoh: AppGame=hollowknight, mygame   |  nama proses kelihatan di menu klik kanan (\"Sekarang: ...\")",
                    "AppLaptop=" + AppLaptop, "AppNonton=" + AppNonton, "AppGame=" + AppGame, "AppMusik=" + AppMusik,
                    "",
                    "X=" + X, "Y=" + Y, "Size=" + Size, "Theme=" + Palette.All[Theme].Key, "Mode=" + Mode, "Headphone=" + Headphone,
                    "Counter=" + B(Counter), "Mouse=" + B(Mouse), "ClickThrough=" + B(ClickThrough), "Walk=" + B(Walk),
                    "BreakMin=" + BreakMin, "Greet=" + B(Greet), "LastPagi=" + LastPagi, "LastSiang=" + LastSiang, "Ultah=" + Ultah, "LastUltah=" + LastUltah,
                    "Total=" + Total });
                if (File.Exists(FilePath))
                {
                    try { File.Replace(tmp, FilePath, BackupPath, true); }
                    catch { File.Copy(FilePath, BackupPath, true); File.Copy(tmp, FilePath, true); File.Delete(tmp); }
                }
                else File.Move(tmp, FilePath);
            }
            catch { }
        }

        static string B(bool v) { return v ? "1" : "0"; }
    }

    class Face
    {
        public int Eyes;            // 0 buka, 1 merem, 2 senang (^ ^)
        public float Look;          // lirik ke bawah (+) / atas (-)
        public float LookX;         // lirik ke kanan (+) / kiri (-)
        public bool Big;            // mata membesar (lagi berburu)
        public float Yawn;          // 0..1 menguap (mulut terbuka lebar)
        public bool Sleepy;         // mata sayu (larut malam)
        public bool NightCap;       // topi tidur
        public bool Glasses, Headphones, Brows, Tongue, MouthO;
        public float Puff, Munch;   // hamster ngunyah: pipi menggembung (px) & gerak mulut (-1..1)
        public bool Shades;         // kacamata hitam (Jumat sore)
        public bool PartyHat;       // topi pesta (ulang tahun)
        public Color Glow = Color.Empty;
    }

    // ---------------------------------------------------------
    //  Jendela transparan per-piksel (dipakai kucing di meja & kucing jalan)
    // ---------------------------------------------------------
    class LayeredWindow : Form
    {
        public LayeredWindow(string title)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = title;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000;     // WS_EX_LAYERED   : transparan per-piksel
                cp.ExStyle |= 0x80;        // WS_EX_TOOLWINDOW: tidak muncul di Alt+Tab
                cp.ExStyle |= 0x8;         // WS_EX_TOPMOST   : selalu di atas
                cp.ExStyle |= 0x08000000;  // WS_EX_NOACTIVATE: diklik tidak mencuri fokus
                return cp;
            }
        }

        public void SetClickThrough(bool on)
        {
            int ex = Native.GetWindowLong(Handle, -20);
            if (on) ex |= 0x20; else ex &= ~0x20;
            Native.SetWindowLong(Handle, -20, ex);
        }

        bool reported = false;

        public void Present(Bitmap bmp, int x, int y) { Present(bmp, x, y, 255); }

        public void Present(Bitmap bmp, int x, int y, byte alpha)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hBmp);
            try
            {
                Native.SIZE sz = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                Native.POINT src = new Native.POINT { x = 0, y = 0 };
                Native.POINT dst = new Native.POINT { x = x, y = y };
                Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };
                if (!Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref sz, memDc, ref src, 0, ref bf, 2) && !reported)
                {
                    reported = true;
                    try { File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now + " UpdateLayeredWindow gagal (" + Text + "): " + Marshal.GetLastWin32Error() + Environment.NewLine); } catch { }
                }
            }
            finally
            {
                Native.SelectObject(memDc, old);
                Native.DeleteObject(hBmp);
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    // ---------------------------------------------------------
    //  KUCING
    // ---------------------------------------------------------
    class CatForm : LayeredWindow
    {
        // ukuran kanvas dasar (semua koordinat gambar pakai ukuran ini)
        const int BW = 260, BH = 200;   // kucing di meja
        const int WW = 220, WH = 150;   // kucing jalan-jalan
        static readonly float[] SizeMul = { 0.7f, 1.0f, 1.4f };
        static readonly string[] SizeName = { "Kecil", "Sedang", "Besar" };
        static readonly string[] ActName = { "Ngetik", "Main laptop", "Nonton", "Main game" };

        // ---- atur perilaku di sini ----
        const double WanderAfterSeconds = 15;   // diam segini -> turun jalan-jalan
        const double SleepOutSeconds = 60;      // diam segini -> tidur di luar meja
        const double SleepAfterSeconds = 25;    // kalau jalan-jalan dimatikan: tidur di meja
        const float WalkSpeed = 55f;            // piksel/detik
        const float RunMultiplier = 6f;         // kecepatan lari pulang

        Settings cfg;
        Palette pal;
        float dpi = 1f, scale = 1f;
        Bitmap canvas, wcanvas;
        LayeredWindow walker;
        System.Windows.Forms.Timer timer;
        NotifyIcon tray;
        ContextMenuStrip menu;
        Icon trayIcon;
        Random rnd = new Random();
        uint ownPid = (uint)Process.GetCurrentProcess().Id;

        // hook keyboard & mouse global (hanya mendeteksi "ada tombol ditekan", tidak menyimpan apa yang diketik)
        Native.LowLevelProc kbProc, msProc;
        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;

        Dictionary<int, DateTime> heldL = new Dictionary<int, DateTime>();
        Dictionary<int, DateTime> heldR = new Dictionary<int, DateTime>();
        Queue<DateTime> recent = new Queue<DateTime>();
        DateTime leftUntil = DateTime.MinValue, rightUntil = DateTime.MinValue;
        DateTime lastInput = DateTime.Now, hlUntil = DateTime.MinValue, lastTick = DateTime.Now;
        DateTime nextBlink = DateTime.Now.AddSeconds(3), blinkEnd = DateTime.MinValue;
        DateTime petUntil = DateTime.MinValue, landUntil = DateTime.MinValue;
        DateTime startTime = DateTime.Now;
        int hlKey = -1, hlBtn = -1, hlPad = -1, frame = 0;
        float leftT = 0f, rightT = 0f;

        // aktivitas
        Act autoAct = Act.Ngetik, act = Act.Ngetik;
        // kursor
        const double SwipeDur = 0.38;           // lama sekali cakar (detik)
        Point lastMouse;
        DateTime mouseMoved = DateTime.MinValue;
        float lookX = 0, lookY = 0, wLookX = 0, wLookY = 0;
        bool hunting = false, wasNear = false, swipeRight = false, chasing = false;
        bool wIdleAct = false; // aksi santai saat berhenti: hamster lari di roda, fox mengendus, kucing jilat kaki

        // duduk di atas jendela aktif
        float wy = float.NaN, wvy = 0;        // posisi atas jendela kucing jalan (layar) & kecepatan jatuh
        bool wPerched = false, wPerchPending = false, testPerch = false;
        IntPtr perchHwnd = IntPtr.Zero;
        Rectangle perchRect;
        DateTime jumpStart; float jumpFromY;
        float FloorY { get { return Bottom - walker.Height; } }
        float FootY { get { return 144 * scale; } }   // telapak kaki di kanvas jalan

        // ngintip dari tepi layar kalau lama disembunyikan
        const double PeekAfterMin = 10, PeekEveryMin = 5, PeekDur = 5.0;
        DateTime nextPeek = DateTime.MaxValue, peekStart = DateTime.MinValue;
        bool peeking = false; float peekY;

        // sambutan heboh kalau kamu balik setelah lama tidak aktif
        const double WelcomeAfterMin = 5, WelcomeDur = 4.0;
        DateTime welcomeStart = DateTime.MinValue;
        bool welcomePending = false;
        static float cheer, cheerT;   // 0..1 tangan melambai (dipakai StretchPaws)
        static bool testJumat = false; // --tes-jumat: paksa kacamata hitam

        static bool testUltah = false; // --tes-ultah
        bool IsUltah(DateTime now) { return testUltah || now.ToString("dd-MM") == cfg.Ultah.Trim().Replace('/', '-'); }

        bool JumatSore(DateTime now) { return testJumat || (now.DayOfWeek == DayOfWeek.Friday && Clock(now) >= 15 * 60); }
        DateTime alertUntil = DateTime.MinValue, nextSwipe = DateTime.MinValue, swipeStart = DateTime.MinValue, caughtUntil = DateTime.MinValue;
        PointF swipeTarget, caughtAt;

        bool fgMusic = false, spotifyOn = false, browserMusic = false, music = false;
        DateTime lastSound = DateTime.MinValue;
        string detected = "-";
        Dictionary<uint, string[]> procCache = new Dictionary<uint, string[]>();
        HashSet<string> exLaptop, exNonton, exGame, exMusik;
        DateTime settingsStamp = DateTime.MinValue;

        // jalan-jalan
        bool away = false;
        Walk wState = Walk.Jalan;
        float wx = 0, wTarget = 0, wPhase = 0;
        int dir = 1;
        DateTime wUntil = DateTime.MinValue;

        public CatForm() : base("Kucing Ketik")
        {
            cfg = Settings.Load();
            pal = Palette.All[cfg.Theme];
            LoadExtraApps();

            walker = new LayeredWindow("Kucing Jalan");
            walker.MouseDown += OnWalkerMouseDown;
            bubbleWin = new LayeredWindow("Kucing Bicara");
            bubbleWin.MouseDown += OnBubbleMouseDown;

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            ApplySize(false);
            PlaceWindow();

            BuildMenu();
            trayIcon = MakeIcon();
            tray = new NotifyIcon();
            tray.Icon = trayIcon;
            tray.Text = Palette.KindName[pal.Kind] + " Ketik";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ToggleVisible(); };

            MouseDown += OnHomeMouseDown;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            SetClickThrough(cfg.ClickThrough);
            IntPtr force = walker.Handle; // buat handle jendela jalan
            walker.SetClickThrough(cfg.ClickThrough);
            IntPtr force2 = bubbleWin.Handle;
            bubbleWin.SetClickThrough(cfg.ClickThrough);

            kbProc = KeyboardHook;
            msProc = MouseHook;
            IntPtr mod = Native.GetModuleHandle(null);
            kbHook = Native.SetWindowsHookEx(13, kbProc, mod, 0); // WH_KEYBOARD_LL
            msHook = Native.SetWindowsHookEx(14, msProc, mod, 0); // WH_MOUSE_LL

            // opsi tes:  --jam=23:30   --tes-istirahat  --tes-pagi  --tes-siang  --tes-malam
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (!a.StartsWith("--jam=")) continue;
                string[] hm = a.Substring(6).Split(':', '.');
                int hh, mm = 0;
                if (int.TryParse(hm[0], out hh)) { if (hm.Length > 1) int.TryParse(hm[1], out mm); clockOverride = hh * 60 + mm; }
            }

            Detect();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 33; // ~30 fps
            timer.Tick += delegate { SafeTick(); };
            timer.Start();
            SafeTick();
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "--jalan") > 0) StartWalk(DateTime.Now);
            if (Array.IndexOf(args, "--tes-istirahat") > 0) BreakReminder(DateTime.Now);
            if (Array.IndexOf(args, "--tes-pagi") > 0) { string keep = cfg.LastPagi; GreetPagi(DateTime.Now); cfg.LastPagi = keep; SaveCfg(); }
            if (Array.IndexOf(args, "--tes-siang") > 0) { string keep = cfg.LastSiang; GreetSiang(DateTime.Now); cfg.LastSiang = keep; SaveCfg(); }
            if (Array.IndexOf(args, "--tes-malam") > 0) GreetMalam(DateTime.Now);
            if (Array.IndexOf(args, "--tes-jumat") > 0) testJumat = true;
            if (Array.IndexOf(args, "--tes-jendela") > 0) { testPerch = true; StartWalk(DateTime.Now); }
            if (Array.IndexOf(args, "--tes-intip") > 0) { ToggleVisible(); nextPeek = DateTime.Now.AddSeconds(2); }
            if (Array.IndexOf(args, "--tes-ultah") > 0) { testUltah = true; cfg.LastUltah = ""; }
            if (Array.IndexOf(args, "--tes-sambut") > 0) welcomePending = true;
            int snap = Array.IndexOf(args, "--snap");
            if (snap > 0 && snap + 1 < args.Length) { Snapshot(args[snap + 1]); BeginInvoke(new MethodInvoker(Close)); }
        }

        // untuk ngecek gambar: KucingKetik.exe --snap <folder>  -> simpan pose jalan-jalan sebagai PNG
        void Snapshot(string folder)
        {
            DateTime now = DateTime.Now;
            Walk[] states = { Walk.Jalan, Walk.Diam, Walk.Tidur };
            Palette keep = pal;
            for (int k = 0; k < Palette.KindName.Length; k++) // semua jenis hewan (warna pertama)
            {
                pal = Array.Find(Palette.All, p => p.Kind == k);
                string nm = Palette.KindName[k];
                for (int i = 0; i < states.Length; i++)
                {
                    wState = states[i]; dir = i == 1 ? -1 : 1; wPhase = 0.8f;
                    using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1f);
                    wcanvas.Save(Path.Combine(folder, nm + "_jalan_" + states[i] + ".png"));
                }
                // aksi santai saat berhenti (roda / mengendus / jilat kaki)
                wState = Walk.Diam; dir = 1; wIdleAct = true;
                using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1f);
                wcanvas.Save(Path.Combine(folder, nm + "_santai.png"));
                wIdleAct = false;
                bool m = music; music = true; // pose di meja + headphone
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
                canvas.Save(Path.Combine(folder, nm + "_meja.png"));
                music = m;
            }
            // animasi khas: fox di puncak terkaman (t=0.4) & hamster ngunyah (t=1.1)
            pal = Array.Find(Palette.All, p => p.Kind == 2); wState = Walk.Diam; dir = 1; chasing = true;
            using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 0.4f);
            wcanvas.Save(Path.Combine(folder, "anim_fox_terkam.png"));
            chasing = false;
            pal = Array.Find(Palette.All, p => p.Kind == 1);
            using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1.1f);
            wcanvas.Save(Path.Combine(folder, "anim_hamster_ngunyah.png"));
            // efek: panik ngetik, sambutan, Jumat sore (pakai kucing)
            pal = Palette.All[0];
            for (int i = 0; i < 12; i++) recent.Enqueue(now);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_panik.png"));
            recent.Clear();
            welcomeStart = now.AddSeconds(-0.9);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_sambut.png"));
            welcomeStart = DateTime.MinValue;
            bool tj = testJumat; testJumat = true;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_jumat.png"));
            testJumat = tj;
            bool tu = testUltah; testUltah = true; bool tj2 = testJumat; testJumat = false;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_ultah.png"));
            wState = Walk.Diam; dir = 1;
            using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1f);
            wcanvas.Save(Path.Combine(folder, "efek_ultah_jalan.png"));
            testUltah = tu; testJumat = tj2;
            using (Graphics g = Begin(wcanvas)) DrawPeek(g, 1f, 1f);
            wcanvas.Save(Path.Combine(folder, "efek_intip.png"));

            foreach (Palette p in Palette.All) // pose meja untuk semua warna
            {
                pal = p;
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
                canvas.Save(Path.Combine(folder, "warna_" + p.Key.Replace('/', '_') + ".png"));
            }
            pal = keep;
        }

        // error dicatat ke %APPDATA%\KucingKetik\error.log supaya kucing tidak "membeku"
        void SafeTick()
        {
            try { Tick(); }
            catch (Exception ex)
            {
                try { File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now + " " + ex + Environment.NewLine); } catch { }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (timer != null) timer.Stop();
            if (kbHook != IntPtr.Zero) Native.UnhookWindowsHookEx(kbHook);
            if (msHook != IntPtr.Zero) Native.UnhookWindowsHookEx(msHook);
            cfg.X = Left; cfg.Y = Top;
            SaveCfg();
            walker.Close();
            bubbleWin.Close();
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosing(e);
        }

        // ---------------- ukuran, posisi, pengaturan ----------------
        void ApplySize(bool keepBottomRight)
        {
            int oldR = Right, oldB = Bottom;
            scale = SizeMul[cfg.Size] * dpi;
            int w = (int)Math.Ceiling(BW * scale), h = (int)Math.Ceiling(BH * scale);
            if (canvas != null) canvas.Dispose();
            canvas = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            Size = new Size(w, h);
            if (keepBottomRight) Location = new Point(oldR - w, oldB - h);

            int ww = (int)Math.Ceiling(WW * scale), wh = (int)Math.Ceiling(WH * scale);
            if (wcanvas != null) wcanvas.Dispose();
            wcanvas = new Bitmap(ww, wh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            walker.Size = new Size(ww, wh);
            if (bubbleBmp != null) { bubbleBmp.Dispose(); bubbleBmp = null; } // balon digambar ulang sesuai ukuran baru
        }

        void PlaceWindow()
        {
            Point p = new Point(cfg.X, cfg.Y);
            bool ok = false;
            if (cfg.X != int.MinValue)
                foreach (Screen s in Screen.AllScreens)
                    if (s.WorkingArea.IntersectsWith(new Rectangle(p, new Size(Width / 2, Height / 2)))) ok = true;
            if (!ok)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                p = new Point(wa.Right - Width - 24, wa.Bottom - Height);
            }
            Location = p;
        }

        static HashSet<string> ParseList(string s)
        {
            HashSet<string> h = new HashSet<string>();
            foreach (string part in s.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string v = part.Trim().ToLowerInvariant();
                if (v.EndsWith(".exe")) v = v.Substring(0, v.Length - 4);
                if (v.Length > 0) h.Add(v);
            }
            return h;
        }

        void LoadExtraApps()
        {
            exLaptop = ParseList(cfg.AppLaptop); exNonton = ParseList(cfg.AppNonton);
            exGame = ParseList(cfg.AppGame); exMusik = ParseList(cfg.AppMusik);
        }

        void SaveCfg()
        {
            CheckSettingsFile();
            cfg.Save();
            try { settingsStamp = File.GetLastWriteTimeUtc(Settings.FilePath); } catch { }
        }

        // kalau settings.ini diedit manual (mis. lewat Notepad), ambil daftar aplikasinya
        void CheckSettingsFile()
        {
            try
            {
                if (!File.Exists(Settings.FilePath)) return;
                DateTime st = File.GetLastWriteTimeUtc(Settings.FilePath);
                if (st == settingsStamp) return;
                settingsStamp = st;
                Settings f = Settings.Load();
                cfg.AppLaptop = f.AppLaptop; cfg.AppNonton = f.AppNonton; cfg.AppGame = f.AppGame; cfg.AppMusik = f.AppMusik;
                LoadExtraApps();
            }
            catch { }
        }

        // ---------------- input ----------------
        static bool IsLeftKey(int vk)
        {
            if (vk >= 0x31 && vk <= 0x35) return true;      // 1-5
            if (vk >= 0x70 && vk <= 0x74) return true;      // F1-F5
            switch (vk)
            {
                case 0x51: case 0x57: case 0x45: case 0x52: case 0x54: // Q W E R T
                case 0x41: case 0x53: case 0x44: case 0x46: case 0x47: // A S D F G
                case 0x5A: case 0x58: case 0x43: case 0x56: case 0x42: // Z X C V B
                case 0x09: case 0x14: case 0x1B: case 0xC0:            // Tab Caps Esc `
                case 0xA0: case 0xA2: case 0xA4: case 0x5B:            // Shift Ctrl Alt Win kiri
                    return true;
            }
            return false;
        }

        IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                int vk = Marshal.ReadInt32(lParam);
                bool down = msg == 0x100 || msg == 0x104;
                bool up = msg == 0x101 || msg == 0x105;
                if (vk == 0x20) // spasi = dua tangan
                {
                    if (down && !heldL.ContainsKey(vk)) { heldL[vk] = DateTime.Now; heldR[vk] = DateTime.Now; Hit(2, true); }
                    if (up) { heldL.Remove(vk); heldR.Remove(vk); }
                }
                else
                {
                    Dictionary<int, DateTime> held = IsLeftKey(vk) ? heldL : heldR;
                    if (down && !held.ContainsKey(vk)) { held[vk] = DateTime.Now; Hit(held == heldL ? 0 : 1, true); }
                    if (up) held.Remove(vk);
                }
            }
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && cfg.Mouse)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x201 || msg == 0x204) Hit(1, false); // klik kiri / kanan -> tangan kanan
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        void Hit(int side, bool count)
        {
            DateTime now = DateTime.Now;
            if ((now - lastInput).TotalMinutes >= WelcomeAfterMin) welcomePending = true; // lama pergi -> siapkan sambutan
            lastInput = now;
            lastRealInput = now;
            if (count) cfg.Total++;
            if (away && wState != Walk.Pulang) wState = Walk.Pulang; // kamu aktif lagi -> kucing lari pulang
            if (side == 0 || side == 2) { leftUntil = now.AddMilliseconds(90); hlKey = rnd.Next(3) * 10 + rnd.Next(5); hlPad = rnd.Next(4); }
            if (side == 1 || side == 2) { rightUntil = now.AddMilliseconds(90); hlKey = rnd.Next(3) * 10 + 5 + rnd.Next(5); hlBtn = rnd.Next(4); }
            hlUntil = now.AddMilliseconds(120);
            recent.Enqueue(now);
        }

        static void DropStale(Dictionary<int, DateTime> d, DateTime now)
        {
            // jaga-jaga kalau "tombol dilepas" tidak terdeteksi (mis. saat lock screen)
            List<int> old = null;
            foreach (KeyValuePair<int, DateTime> kv in d)
                if ((now - kv.Value).TotalSeconds > 5) { if (old == null) old = new List<int>(); old.Add(kv.Key); }
            if (old != null) foreach (int k in old) d.Remove(k);
        }

        // ---------------- deteksi aplikasi aktif ----------------
        static bool In(string name, string[] list) { return Array.IndexOf(list, name) >= 0; }

        static bool ContainsAny(string text, string[] words)
        {
            foreach (string w in words) if (text.Contains(w)) return true;
            return false;
        }

        void ProcInfo(uint pid, out string name, out string path)
        {
            string[] info;
            if (!procCache.TryGetValue(pid, out info))
            {
                string p = "", n = "";
                IntPtr h = Native.OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
                if (h != IntPtr.Zero)
                {
                    StringBuilder sb = new StringBuilder(1024);
                    int size = sb.Capacity;
                    if (Native.QueryFullProcessImageName(h, 0, sb, ref size)) p = sb.ToString();
                    Native.CloseHandle(h);
                }
                if (p.Length > 0) n = Path.GetFileNameWithoutExtension(p);
                else { try { using (Process pr = Process.GetProcessById((int)pid)) n = pr.ProcessName; } catch { } }
                info = new string[] { n.ToLowerInvariant(), p.ToLowerInvariant() };
                if (procCache.Count > 300) procCache.Clear();
                procCache[pid] = info;
            }
            name = info[0]; path = info[1];
        }

        static bool IsFullscreen(IntPtr hwnd)
        {
            Native.RECT r;
            if (!Native.GetWindowRect(hwnd, out r)) return false;
            Rectangle b = Screen.FromHandle(hwnd).Bounds;
            return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
        }

        void Detect()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero) return;
            uint pid;
            Native.GetWindowThreadProcessId(fg, out pid);
            if (pid == ownPid) return;

            string name, path;
            ProcInfo(pid, out name, out path);
            StringBuilder sb = new StringBuilder(512);
            Native.GetWindowText(fg, sb, sb.Capacity);
            string title = sb.ToString().ToLowerInvariant();
            StringBuilder cls = new StringBuilder(128);
            Native.GetClassName(fg, cls, cls.Capacity);
            string c = cls.ToString();

            Act a = Act.Ngetik;
            bool m = false;
            bool browser = In(name, Apps.Browsers);
            bool musicTitle = browser && Apps.IsMusicTitle(title);
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd")
                a = Act.Ngetik;
            else if (In(name, Apps.Musik) || exMusik.Contains(name) || title.Contains("youtube music")
                     || (musicTitle && !ContainsAny(title, Apps.VideoTitles)))
                m = true;                       // aplikasi / situs musik -> ngetik + headphone
            else if (In(name, Apps.Nonton) || exNonton.Contains(name) || (browser && ContainsAny(title, Apps.VideoTitles)))
            {
                a = Act.Nonton;
                m = musicTitle;                 // video musik (M/V, lirik, playlist...) -> nonton + headphone
            }
            else if (In(name, Apps.Game) || exGame.Contains(name) || ContainsAny(path, Apps.GamePaths)
                     || (!browser && !In(name, Apps.NotGame) && !In(name, Apps.Laptop) && IsFullscreen(fg)))
                a = Act.Game;
            else if (In(name, Apps.Laptop) || exLaptop.Contains(name))
                a = Act.Laptop;

            autoAct = a;
            fgMusic = m;
            detected = (name.Length > 0 ? name : "?") + "  →  " + ActName[(int)a] + (m ? " + musik" : "");
        }

        // cari tab musik di SEMUA jendela browser (lagu tetap jalan walau kamu pindah aplikasi)
        bool ScanBrowsersForMusic()
        {
            bool found = false;
            Native.EnumWindowsProc cb = delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h)) return true;
                int len = Native.GetWindowTextLength(h);
                if (len == 0) return true;
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                string name, path;
                ProcInfo(pid, out name, out path);
                if (!In(name, Apps.Browsers)) return true;
                StringBuilder sb = new StringBuilder(len + 1);
                Native.GetWindowText(h, sb, sb.Capacity);
                if (Apps.IsMusicTitle(sb.ToString().ToLowerInvariant())) { found = true; return false; }
                return true;
            };
            Native.EnumWindows(cb, IntPtr.Zero);
            GC.KeepAlive(cb);
            return found;
        }

        // Spotify sedang memutar = judul jendelanya "Artis - Lagu" (bukan "Spotify ...")
        static bool SpotifyPlaying()
        {
            bool on = false;
            Process[] ps = Process.GetProcessesByName("Spotify");
            foreach (Process p in ps)
            {
                try
                {
                    string t = p.MainWindowTitle;
                    if (t.Length > 0 && !t.StartsWith("Spotify")) on = true;
                }
                catch { }
                p.Dispose();
            }
            return on;
        }

        // ---------------- loop animasi ----------------
        void Tick()
        {
            DateTime now = DateTime.Now;
            float dt = (float)Math.Min(0.1, (now - lastTick).TotalSeconds);
            lastTick = now;
            frame++;

            DropStale(heldL, now); DropStale(heldR, now);
            while (recent.Count > 0 && (now - recent.Peek()).TotalSeconds > 1) recent.Dequeue();

            if (frame % 15 == 0) Detect();
            if (frame % 15 == 5)
            {
                float peak = AudioMeter.Peak();               // -1 = tidak bisa dibaca -> anggap ada suara
                if (peak < 0 || peak > 0.003f) lastSound = now;
            }
            if (frame % 60 == 0) spotifyOn = SpotifyPlaying();
            if (frame % 60 == 20) browserMusic = ScanBrowsersForMusic();
            if (frame % 60 == 30) CheckSettingsFile();
            if (frame % 900 == 0) SaveCfg(); // simpan tiap ~30 detik

            act = cfg.Mode >= 0 ? (Act)cfg.Mode : autoAct;
            bool soundOn = (now - lastSound).TotalSeconds < 4;  // lagu di-pause -> headphone dilepas
            music = cfg.Headphone == 1 || (cfg.Headphone == 0 && (spotifyOn || (soundOn && (fgMusic || browserMusic))));

            double idle = (now - lastInput).TotalSeconds;
            bool lazy = act == Act.Ngetik || act == Act.Laptop; // nonton & main game nggak ditinggal
            if (!away && cfg.Walk && lazy && idle > WanderAfterSeconds && Visible && !wasNear) StartWalk(now);
            bool sleeping = !away && !cfg.Walk && lazy && idle > SleepAfterSeconds && !wasNear;

            float tl = (sleeping || heldL.Count > 0 || now < leftUntil) ? 1f : 0f;
            float tr = (sleeping || heldR.Count > 0 || now < rightUntil) ? 1f : 0f;
            float speed = sleeping ? 0.08f : 0.65f;
            leftT += (tl - leftT) * speed;
            rightT += (tr - rightT) * speed;

            if (now >= nextBlink) { blinkEnd = now.AddMilliseconds(140); nextBlink = now.AddMilliseconds(2500 + rnd.Next(3500)); }

            Point cp = Cursor.Position;
            if (cp != lastMouse) { lastMouse = cp; mouseMoved = now; }
            UpdateLook(now, sleeping);
            UpdateTimeEvents(now, idle);

            if (away) UpdateWalker(now, dt, idle);

            if (Visible)
            {
                RenderHome(now, sleeping);
                if (away) RenderWalker(now);
            }
            else UpdatePeek(now);

            // hemat CPU: kecepatan gambar menyesuaikan keadaan
            //   disembunyikan (tidak ngintip) -> 4 fps (cuma cek logika, tidak menggambar)
            //   tidur                         -> 10 fps
            //   diam lama di meja             -> 15 fps
            //   selain itu                    -> 30 fps
            bool busy = MouseActive(now) || music || now < bubbleEnd || now < welcomeStart.AddSeconds(WelcomeDur) || now < petUntil;
            int iv = !Visible ? (peeking ? 33 : 250)
                   : (sleeping || (away && wState == Walk.Tidur)) && !busy ? 100
                   : ((!away && idle > 20) || (away && wState == Walk.Diam && !chasing && !wIdleAct && !wPerched)) && !busy ? 66
                   : 33;
            if (timer.Interval != iv) timer.Interval = iv;
            RenderBubble(now);
        }

        // ---------------- ngikutin kursor ----------------
        bool MouseActive(DateTime now) { return (now - mouseMoved).TotalSeconds < 3; }

        // arah lirikan (-1..1). Kalau kursor dekat sekali, lirikannya melemah supaya tidak juling.
        static void Aim(float dx, float dy, float soft, out float x, out float y)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            float k = Math.Min(1f, d / soft) / Math.Max(d, 0.001f);
            x = dx * k; y = dy * k;
        }

        void UpdateLook(DateTime now, bool sleeping)
        {
            bool mouse = MouseActive(now);
            bool fast = recent.Count >= 6;
            float tx = 0f, ty = act == Act.Game ? 0.6f : act == Act.Nonton ? -0.4f : 0f; // lirikan bawaan tiap aktivitas
            bool near = false;

            if (!away && Visible && !sleeping)
            {
                if (fast) { tx = 0f; ty = 1f; }  // lagi ngetik cepat -> lihat keyboard
                else if (mouse) Aim(lastMouse.X - (Left + 130 * scale), lastMouse.Y - (Top + 80 * scale), 40 * scale, out tx, out ty);

                // kursor dalam koordinat kanvas kucing
                float cx = (lastMouse.X - Left) / scale, cy = (lastMouse.Y - Top) / scale;
                bool canHunt = act == Act.Ngetik || act == Act.Laptop;
                bool typing = (now - lastInput).TotalSeconds < 1.5;
                near = mouse && canHunt && !typing && cx > -50 && cx < BW + 50 && cy > -70 && cy < 135;
                if (near)
                {
                    if (!wasNear) { alertUntil = now.AddMilliseconds(600); nextSwipe = now.AddMilliseconds(700); } // "!" lalu siap-siap
                    if (now >= nextSwipe && (now - swipeStart).TotalSeconds > SwipeDur)
                    {
                        swipeStart = now;
                        swipeRight = cx >= 130;
                        swipeTarget = new PointF(cx, cy);
                        nextSwipe = now.AddMilliseconds(1100 + rnd.Next(900));
                    }
                }
            }
            wasNear = near;
            hunting = near;
            lookX += (tx - lookX) * 0.25f;
            lookY += (ty - lookY) * 0.25f;
        }

        float SwipeK(DateTime now)
        {
            double e = (now - swipeStart).TotalSeconds;
            return e >= 0 && e < SwipeDur ? (float)Math.Sin(Math.PI * e / SwipeDur) : 0f;
        }

        // tangan menjangkau target, tapi panjang tangan terbatas
        static PointF Reach(PointF shoulder, PointF target)
        {
            float dx = target.X - shoulder.X, dy = target.Y - shoulder.Y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy), max = 80f;
            if (d > max) { dx *= max / d; dy *= max / d; }
            return new PointF(shoulder.X + dx, Math.Max(25f, shoulder.Y + dy));
        }

        // ---------------- waktu & pengingat ----------------
        const double YawnDur = 1.8, StretchDur = 2.6;
        int clockOverride = -1;   // untuk tes: --jam=23:30
        DateTime sessionStart = DateTime.MinValue, breakSnooze = DateTime.MinValue, lastRealInput = DateTime.MinValue;
        DateTime nightNext = DateTime.MinValue, nextYawn = DateTime.MinValue;
        DateTime yawnStart = DateTime.MinValue, stretchStart = DateTime.MinValue;

        int Clock(DateTime now) { return clockOverride >= 0 ? clockOverride : now.Hour * 60 + now.Minute; }
        static bool IsPagi(int m) { return m >= 5 * 60 && m < 10 * 60; }          // 05.00 - 10.00
        static bool IsSiang(int m) { return m >= 12 * 60 && m < 13 * 60; }        // 12.00 - 13.00
        static bool IsMalam(int m) { return m >= 22 * 60 || m < 4 * 60; }         // 22.00 - 04.00 : topi tidur
        static bool IsLarut(int m) { return m >= 22 * 60 || m < 4 * 60; }         // 22.00 - 04.00 : ngantuk + ingetin tidur

        string ClockText(DateTime now)
        {
            int m = Clock(now);
            return (m / 60).ToString("00") + "." + (m % 60).ToString("00");
        }

        static string Duration(TimeSpan d)
        {
            int mins = (int)d.TotalMinutes, h = mins / 60, mm = mins % 60;
            if (h == 0) return mins + " menit";
            return h + " jam" + (mm >= 5 ? " " + mm + " menit" : "");
        }

        string Pick(params string[] options) { return options[rnd.Next(options.Length)]; }

        void Yawn(DateTime now) { yawnStart = now; }
        void Stretch(DateTime now) { stretchStart = now; yawnStart = now.AddSeconds(0.4); }

        // 0 -> 1 -> 0 selama 'dur' detik, dengan puncak yang agak lama
        static float Pulse(DateTime start, double dur, DateTime now)
        {
            double e = (now - start).TotalSeconds;
            if (e < 0 || e >= dur) return 0f;
            return (float)Math.Min(1.0, Math.Sin(Math.PI * e / dur) * 1.6);
        }

        void UpdateTimeEvents(DateTime now, double idle)
        {
            if (welcomePending && !away) // tunggu sampai sudah di meja (kalau lagi jalan-jalan, lari pulang dulu)
            {
                welcomePending = false;
                welcomeStart = now;
                Say(Pick("Kamu balik!! Kangen tauuu~", "Yeaaay akhirnya dateng lagi!", "Akhirnya! Aku nungguin dari tadi lho~", "Hore! Kirain nggak balik-balik..."),
                    "♥", Palette.C(0xFF5C8A), 4, false);
            }
            // sesi kerja: istirahat beneran (diam 5 menit) -> hitungan mulai dari nol
            if (idle > 300) sessionStart = DateTime.MinValue;
            else if (sessionStart == DateTime.MinValue) sessionStart = lastInput;

            if (!Visible) return;
            int m = Clock(now);

            if (IsLarut(m) && !away && now >= nextYawn) // larut malam: sering menguap
            {
                Yawn(now);
                nextYawn = now.AddSeconds(150 + rnd.Next(180));
            }

            bool active = (now - lastRealInput).TotalSeconds < 3; // pesan cuma muncul pas kamu beneran ngetik/klik
            if (!active || now < bubbleEnd) return;

            if (cfg.BreakMin > 0 && sessionStart != DateTime.MinValue && now >= breakSnooze
                && (now - sessionStart).TotalMinutes >= cfg.BreakMin)
            {
                BreakReminder(now);
                return;
            }
            if (!cfg.Greet) return;
            string today = now.ToString("yyyy-MM-dd");
            if (IsUltah(now) && cfg.LastUltah != today && !away) // ucapan ultah sekali sehari + pesta konfeti
            {
                cfg.LastUltah = today; SaveCfg();
                welcomeStart = now;
                Say(Pick("Selamat ulang tahun!! Semoga sehat, bahagia & lancar semuanya~", "HBD!! Hari ini kamu yang paling spesial!", "Selamat ulang tahun! Kuenya buat kamu semua~"),
                    "🎂", Palette.C(0xFF5C8A), 7, false);
                return;
            }
            if (IsPagi(m) && cfg.LastPagi != today) GreetPagi(now);
            else if (IsSiang(m) && cfg.LastSiang != today) GreetSiang(now);
            else if (IsLarut(m) && now >= nightNext) GreetMalam(now);
        }

        void BreakReminder(DateTime now)
        {
            TimeSpan minimum = TimeSpan.FromMinutes(cfg.BreakMin > 0 ? cfg.BreakMin : 60);
            TimeSpan session = sessionStart == DateTime.MinValue ? minimum : now - sessionStart;
            string d = Duration(session > minimum ? session : minimum); // "Coba sekarang" tetap tampil wajar
            Stretch(now);
            Say(Pick("Udah " + d + " nonstop nih. Istirahat dulu yuk, regangkan badan!",
                     d + " di depan layar... Minum air dulu, istirahatkan mata sebentar ya.",
                     "Udah " + d + "! Coba lihat yang jauh-jauh 20 detik biar mata nggak capek."),
                "⏰", Palette.C(0xFF8C42), 14, true);
            breakSnooze = now.AddMinutes(10); // kalau masih lanjut, diingetin lagi 10 menit kemudian
        }

        void GreetPagi(DateTime now)
        {
            cfg.LastPagi = now.ToString("yyyy-MM-dd"); SaveCfg();
            Stretch(now);
            Say(Pick("Selamat pagi! Semangat hari ini ya.", "Pagi! Udah sarapan belum?", "Pagiii~ Ngopi dulu biar melek."),
                "☀", Palette.C(0xF4A300), 8, false);
        }

        void GreetSiang(DateTime now)
        {
            cfg.LastSiang = now.ToString("yyyy-MM-dd"); SaveCfg();
            Say(Pick("Udah jam makan siang nih. Makan dulu yuk!", "Jam " + ClockText(now) + ", waktunya makan siang. Aku juga udah bawa " + new[] { "ikan", "biji bunga matahari", "buah beri" }[pal.Kind] + "!"),
                "♨", Palette.C(0xE76F51), 9, false);
        }

        void GreetMalam(DateTime now)
        {
            nightNext = now.AddMinutes(45);
            Yawn(now);
            nextYawn = now.AddSeconds(150 + rnd.Next(180));
            Say(Pick("Udah jam " + ClockText(now) + ", tidur yuk biar besok seger.",
                     "Hoaam... jam " + ClockText(now) + " nih. Jangan begadang terus ya.",
                     "Udah malem banget. Simpan kerjaan, terus istirahat yuk."),
                "☾", Palette.C(0x5B7FDB), 10, false);
        }

        // ---------------- balon chat ----------------
        LayeredWindow bubbleWin;
        Bitmap bubbleBmp;
        string bubbleText = "", bubbleIcon = "";
        Color bubbleIconColor;
        DateTime bubbleStart = DateTime.MinValue, bubbleEnd = DateTime.MinValue;
        bool bubbleIsBreak = false;

        void Say(string text, string icon, Color iconColor, double seconds, bool isBreak)
        {
            bubbleText = text; bubbleIcon = icon; bubbleIconColor = iconColor; bubbleIsBreak = isBreak;
            bubbleStart = DateTime.Now; bubbleEnd = bubbleStart.AddSeconds(seconds);
            if (bubbleBmp != null) { bubbleBmp.Dispose(); bubbleBmp = null; }
        }

        void OnBubbleMouseDown(object sender, MouseEventArgs e)
        {
            DateTime now = DateTime.Now;
            if (bubbleIsBreak) breakSnooze = now.AddMinutes(15); // "oke, nanti" -> diingetin lagi 15 menit
            if (bubbleEnd > now.AddSeconds(0.4)) bubbleEnd = now.AddSeconds(0.4);
        }

        void RenderBubble(DateTime now)
        {
            if (now >= bubbleEnd || !Visible)
            {
                if (bubbleWin.Visible) bubbleWin.Hide();
                return;
            }
            if (bubbleBmp == null) bubbleBmp = BuildBubble();

            double inT = (now - bubbleStart).TotalSeconds, outT = (bubbleEnd - now).TotalSeconds;
            float a = (float)Math.Max(0, Math.Min(1, Math.Min(inT / 0.25, outT / 0.4)));

            // di atas kepala kucing (di meja atau yang lagi jalan-jalan)
            float ax, ay;
            if (away) { ax = wx + (dir > 0 ? 148 : WW - 148) * scale; ay = Bottom - walker.Height + 22 * scale; }
            else { ax = Left + 130 * scale; ay = Top + 14 * scale; }
            Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
            int x = (int)(ax - bubbleBmp.Width / 2f), y = (int)(ay - bubbleBmp.Height + (1 - a) * 8 * scale);
            x = Math.Max(wa.Left, Math.Min(wa.Right - bubbleBmp.Width, x));
            y = Math.Max(wa.Top, y);

            bubbleWin.Present(bubbleBmp, x, y, (byte)(a * 255));
            if (!bubbleWin.Visible) bubbleWin.Show();
        }

        Bitmap BuildBubble()
        {
            const float pad = 10, iconW = 24, maxText = 200, tail = 10;
            bool hasIcon = bubbleIcon.Length > 0;
            using (Font f = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                SizeF ts;
                using (Bitmap tmp = new Bitmap(1, 1))
                using (Graphics mg = Graphics.FromImage(tmp))
                    ts = mg.MeasureString(bubbleText, f, (int)maxText);
                float inner = Math.Max(ts.Height, 20);
                float w = pad * 2 + (hasIcon ? iconW : 0) + ts.Width + 4, h = pad * 2 + inner + tail;

                Bitmap b = new Bitmap((int)Math.Ceiling(w * scale) + 2, (int)Math.Ceiling(h * scale) + 2, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.ScaleTransform(scale, scale);
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.FillMode = FillMode.Winding;
                        p.AddPath(RoundRect(2, 2, w - 4, h - tail - 2, 10), false);
                        p.AddPolygon(new PointF[] { P(w / 2 - 9, h - tail - 4), P(w / 2 + 9, h - tail - 4), P(w / 2, h - 2) });
                        using (Pen o = RoundPen(Palette.C(0x3A3A3A), 4f)) g.DrawPath(o, p);
                        using (SolidBrush bg = new SolidBrush(Color.White)) g.FillPath(bg, p);
                    }
                    float tx = pad + 2;
                    if (hasIcon)
                    {
                        Glyph(g, bubbleIcon, 18, bubbleIconColor, pad - 1, pad + (inner - 24) / 2);
                        tx += iconW;
                    }
                    using (SolidBrush tb = new SolidBrush(Palette.C(0x2B2B2B)))
                        g.DrawString(bubbleText, f, tb, new RectangleF(tx, pad + (inner - ts.Height) / 2, ts.Width + 4, ts.Height + 2));
                }
                bubbleWin.Size = b.Size;
                return b;
            }
        }

        // ---------------- jalan-jalan ----------------
        void WalkBounds(out float minX, out float maxX)
        {
            Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
            minX = wa.Left;
            maxX = wa.Right - walker.Width;
        }

        float HomeWalkerX() { return Left + (Width - walker.Width) / 2f; }

        void StartWalk(DateTime now)
        {
            float minX, maxX;
            WalkBounds(out minX, out maxX);
            away = true;
            wx = HomeWalkerX();
            wTarget = minX + (float)rnd.NextDouble() * (maxX - minX);
            wState = Walk.Jalan;
            wy = FloorY; wvy = 0; wPerched = false; wPerchPending = false;
            RenderWalker(now);
            walker.Show();
        }

        void UpdateWalker(DateTime now, float dt, double idle)
        {
            float minX, maxX;
            WalkBounds(out minX, out maxX);

            // kursor digerakkan di dekat kucing -> kejar, lalu berhenti & dongak
            bool mouse = MouseActive(now);
            float mid = wx + walker.Width / 2f, topY = Bottom - walker.Height;
            chasing = mouse && !wPerched && (wState == Walk.Jalan || wState == Walk.Diam)
                      && lastMouse.Y > topY - 260 * scale && Math.Abs(lastMouse.X - mid) < 500 * scale;
            if (chasing)
            {
                wIdleAct = false; wPerchPending = false;
                float tgt = Math.Max(minX, Math.Min(maxX, lastMouse.X - walker.Width / 2f));
                if (Math.Abs(tgt - wx) > 25 * scale) { wTarget = tgt; wState = Walk.Jalan; }
                else if (wState == Walk.Jalan) { wState = Walk.Diam; wUntil = now.AddSeconds(2); }
                if (wState == Walk.Diam) dir = lastMouse.X >= mid ? 1 : -1;
            }

            float spd = WalkSpeed * scale * (chasing ? 2.2f : 1f);
            switch (wState)
            {
                case Walk.Jalan:
                    {
                        float d = wTarget - wx;
                        dir = d >= 0 ? 1 : -1;
                        float step = spd * dt;
                        if (Math.Abs(d) <= step && wPerchPending)
                        {
                            // sampai di bawah jendela -> lompat naik
                            wx = wTarget; wPerchPending = false;
                            wState = Walk.Naik; jumpStart = now; jumpFromY = wy;
                        }
                        else if (Math.Abs(d) <= step)
                        {
                            wx = wTarget; wState = Walk.Diam;
                            wIdleAct = !chasing && rnd.NextDouble() < 0.6; // 60%: lakukan aksi santai lebih lama
                            wUntil = now.AddSeconds(wIdleAct ? 4 + rnd.NextDouble() * 3 : 2 + rnd.NextDouble() * 4);
                        }
                        else wx += dir * step;
                        wPhase += dt * 7f;
                        break;
                    }
                case Walk.Diam:
                    if (chasing) break; // lagi main sama kursor, jangan pergi/tidur
                    if (now >= wUntil)
                    {
                        if (idle > SleepOutSeconds) wState = Walk.Tidur;
                        else if (wPerched) { wPerched = false; wUntil = now.AddSeconds(1.5); } // lompat turun dari jendela
                        else if (rnd.NextDouble() < (testPerch ? 1 : 0.35) && TryPickPerch(minX, maxX)) wState = Walk.Jalan;
                        else { wTarget = minX + (float)rnd.NextDouble() * (maxX - minX); wState = Walk.Jalan; }
                    }
                    break;
                case Walk.Tidur:
                    break;
                case Walk.Naik:
                    {
                        // lompatan melengkung dari lantai ke tepi atas jendela
                        float k = (float)((now - jumpStart).TotalSeconds / 0.7);
                        float goal = perchRect.Top - FootY;
                        if (k >= 1)
                        {
                            wy = goal; wPerched = true; wState = Walk.Diam; wIdleAct = false;
                            wUntil = now.AddSeconds(10 + rnd.NextDouble() * 10);
                        }
                        else wy = jumpFromY + (goal - jumpFromY) * k - (float)Math.Sin(k * Math.PI) * 40 * scale;
                        break;
                    }
                case Walk.Pulang:
                    {
                        wPerched = false; wPerchPending = false;
                        float home = HomeWalkerX();
                        float d = home - wx;
                        dir = d >= 0 ? 1 : -1;
                        float step = spd * RunMultiplier * dt;
                        if (Math.Abs(d) <= step)
                        {
                            away = false;
                            walker.Hide();
                            landUntil = now.AddMilliseconds(300);
                        }
                        else wx += dir * step;
                        wPhase += dt * 20f;
                        break;
                    }
            }
            // ikut jendela yang diduduki; jatuh kalau jendelanya hilang / diminimize / dimaksimalkan / digeser jauh
            if (wPerched || wState == Walk.Naik)
            {
                Rectangle r;
                Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
                if (!WindowRect(perchHwnd, out r) || Native.IsIconic(perchHwnd) || Native.IsZoomed(perchHwnd)
                    || !Native.IsWindowVisible(perchHwnd) || r.Top < wa.Top + 150 * scale)
                {
                    wPerched = false;
                    if (wState == Walk.Naik) wState = Walk.Diam;
                    if (wState == Walk.Diam) wUntil = now.AddSeconds(2);
                }
                else
                {
                    if (wPerched) { wx += r.Left - perchRect.Left; wy = r.Top - FootY; } // ikut terbawa
                    perchRect = r;
                    float m2 = wx + walker.Width / 2f;
                    if (wPerched && (m2 < r.Left || m2 > r.Right)) wPerched = false;
                }
            }

            // gravitasi: kalau tidak duduk di jendela, jatuh ke lantai
            if (float.IsNaN(wy)) wy = FloorY;
            if (!wPerched && wState != Walk.Naik)
            {
                if (wy < FloorY) { wvy += 2400 * scale * dt; wy = Math.Min(FloorY, wy + wvy * dt); }
                else { wy = FloorY; wvy = 0; }
            }

            if (wState != Walk.Pulang) wx = Math.Max(minX, Math.Min(maxX, wx));

            // lirikan kucing jalan (kepala ada di sisi depan badan)
            float tx = 0f, ty = 0f;
            if (mouse && wState != Walk.Tidur)
            {
                float hx = wx + (dir > 0 ? 148 : WW - 148) * scale, hyy = wy + 66 * scale;
                Aim(lastMouse.X - hx, lastMouse.Y - hyy, 40 * scale, out tx, out ty);
                if (dir < 0) tx = -tx; // gambarnya dicerminkan
            }
            wLookX += (tx - wLookX) * 0.25f;
            wLookY += (ty - wLookY) * 0.25f;
        }

        // ---------------- render ----------------
        Graphics Begin(Bitmap bmp)
        {
            Graphics g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(scale, scale);
            return g;
        }

        void RenderHome(DateTime now, bool sleeping)
        {
            float t = (float)(now - startTime).TotalSeconds;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, t, sleeping);
            Present(canvas, Left, Top);
        }

        void RenderWalker(DateTime now)
        {
            float t = (float)(now - startTime).TotalSeconds;
            using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, t);
            walker.Present(wcanvas, (int)wx, (int)(float.IsNaN(wy) ? FloorY : wy));
        }

        // pilih jendela aktif untuk diduduki; target jalan = tepat di bawahnya
        bool TryPickPerch(float minX, float maxX)
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero || h == Handle || h == walker.Handle || (bubbleWin != null && h == bubbleWin.Handle)) return false;
            if (Native.IsIconic(h) || Native.IsZoomed(h) || !Native.IsWindowVisible(h)) return false;
            StringBuilder cls = new StringBuilder(64);
            Native.GetClassName(h, cls, 64);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return false; // desktop & taskbar
            Rectangle r;
            if (!WindowRect(h, out r)) return false;
            Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
            if (r.Top < wa.Top + 150 * scale || r.Width < walker.Width + 20) return false; // kepala bakal kepotong / jendela kekecilan
            float lo = Math.Max(minX, r.Left), hi = Math.Min(maxX, r.Right - walker.Width);
            if (hi <= lo) return false;
            perchHwnd = h; perchRect = r; wPerchPending = true;
            wTarget = lo + (float)rnd.NextDouble() * (hi - lo);
            return true;
        }

        static bool WindowRect(IntPtr h, out Rectangle r)
        {
            r = Rectangle.Empty;
            if (h == IntPtr.Zero || !Native.IsWindow(h)) return false;
            Native.RECT rc;
            // DWMWA_EXTENDED_FRAME_BOUNDS = 9: ukuran jendela tanpa bayangan/border tak terlihat
            if (Native.DwmGetWindowAttribute(h, 9, out rc, Marshal.SizeOf(typeof(Native.RECT))) != 0 && !Native.GetWindowRect(h, out rc)) return false;
            r = Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B);
            return r.Width > 0 && r.Height > 0;
        }

        // ngintip: kepala nongol dari tepi kanan layar, lalu sembunyi lagi
        void UpdatePeek(DateTime now)
        {
            if (!peeking)
            {
                if (now < nextPeek) return;
                Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
                peeking = true; peekStart = now;
                peekY = wa.Top + 80 * scale + (float)rnd.NextDouble() * Math.Max(1f, wa.Height - 300 * scale);
                walker.Show();
            }
            float p = (float)((now - peekStart).TotalSeconds / PeekDur);
            if (p >= 1) { peeking = false; walker.Hide(); nextPeek = now.AddMinutes(PeekEveryMin + rnd.NextDouble() * 3); return; }
            float k = p < 0.15f ? p / 0.15f : p > 0.85f ? (1 - p) / 0.15f : 1f;
            k = k * k * (3 - 2 * k);
            using (Graphics g = Begin(wcanvas)) DrawPeek(g, k, (float)(now - startTime).TotalSeconds);
            Rectangle wa2 = Screen.FromRectangle(Bounds).WorkingArea;
            walker.Present(wcanvas, wa2.Right - walker.Width, (int)peekY);
        }

        void DrawPeek(Graphics g, float k, float t)
        {
            float cx = WW + 40 - k * 72; // dari luar layar masuk
            Face f = new Face();
            f.Eyes = (t % 3.2f) < 0.15f ? 1 : 0;
            f.LookX = -2.5f; f.Look = -0.5f; // melirik ke dalam layar
            GraphicsState s = g.Save();
            g.TranslateTransform(cx, 78); g.RotateTransform(-18); g.TranslateTransform(-cx, -78);
            DrawSmallHead(g, f, cx, 78);
            g.Restore(s);
            using (Pen ol = RoundPen(pal.Outline, 2.2f)) // dua tangan berpegangan di tepi layar
            {
                FillDrawEllipse(g, pal.Body, ol, WW + 2 - k * 22, 104, 20, 13);
                FillDrawEllipse(g, pal.Body, ol, WW + 4 - k * 20, 121, 20, 13);
            }
        }

        // ---------------------------------------------------------
        //  GAMBAR: alat bantu
        // ---------------------------------------------------------
        static PointF P(float x, float y) { return new PointF(x, y); }
        static PointF Lerp(PointF a, PointF b, float k) { return new PointF(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k); }

        static Pen RoundPen(Color c, float w)
        {
            Pen p = new Pen(c, w);
            p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            return p;
        }

        static void FillDrawEllipse(Graphics g, Color fill, Pen outline, float x, float y, float w, float h)
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, x, y, w, h);
            if (outline != null) g.DrawEllipse(outline, x, y, w, h);
        }

        static void FillDrawPath(Graphics g, GraphicsPath gp, Color fill, Color outline, float ow)
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
            using (Pen p = RoundPen(outline, ow)) g.DrawPath(p, gp);
        }

        static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath gp = new GraphicsPath();
            float d = r * 2;
            gp.AddArc(x, y, d, d, 180, 90);
            gp.AddArc(x + w - d, y, d, d, 270, 90);
            gp.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            gp.AddArc(x, y + h - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        static Color Blend(Color a, Color b, float k)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }

        static Color Hue(double h, int alpha)
        {
            h = ((h % 360) + 360) % 360;
            double x = 1 - Math.Abs((h / 60) % 2 - 1), r = 0, g = 0, b = 0;
            if (h < 60) { r = 1; g = x; } else if (h < 120) { r = x; g = 1; } else if (h < 180) { g = 1; b = x; }
            else if (h < 240) { g = x; b = 1; } else if (h < 300) { r = x; b = 1; } else { r = 1; b = x; }
            return Color.FromArgb(alpha, (int)(127 + r * 128), (int)(127 + g * 128), (int)(127 + b * 128));
        }

        static void Glyph(Graphics g, string s, float size, Color c, float x, float y)
        {
            using (Font f = new Font("Segoe UI Symbol", size, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(s, f, b, x, y);
        }

        // ---------------------------------------------------------
        //  GAMBAR: kepala (dipakai di meja, saat jalan, dan ikon tray)
        //  kanvas kepala: pusat (130, 78)
        // ---------------------------------------------------------
        void DrawHead(Graphics g, float hy, Face f)
        {
            using (Pen ol = RoundPen(pal.Outline, 3f))
            {
                // telinga
                if (pal.Kind == 1)
                {
                    // hamster: telinga bulat kecil + pipi tembem
                    FillDrawEllipse(g, pal.Body, ol, 78, 24 + hy, 32, 30);
                    FillDrawEllipse(g, pal.Body, ol, 150, 24 + hy, 32, 30);
                    FillDrawEllipse(g, pal.InnerEar, null, 85, 31 + hy, 18, 16);
                    FillDrawEllipse(g, pal.InnerEar, null, 157, 31 + hy, 18, 16);
                    float pu = f.Puff; // pipi menggembung waktu ngunyah
                    FillDrawEllipse(g, pal.Body, ol, 60 - pu, 76 - pu * 0.5f + hy, 46 + pu, 42 + pu);
                    FillDrawEllipse(g, pal.Body, ol, 154, 76 - pu * 0.5f + hy, 46 + pu, 42 + pu);
                }
                else
                {
                    bool fox = pal.Kind == 2; // fox: telinga lebih tinggi & runcing
                    if (fox && pal.Name == "Fennec")
                    {
                        // fennec: telinga sangat lebar, ujung condong keluar
                        PointF[] fl = { P(70, 74 + hy), P(62, 14 + hy), P(122, 36 + hy) };
                        PointF[] fr = { P(190, 74 + hy), P(198, 14 + hy), P(138, 36 + hy) };
                        PointF[] fl2 = { P(80, 62 + hy), P(70, 26 + hy), P(110, 40 + hy) };
                        PointF[] fr2 = { P(180, 62 + hy), P(190, 26 + hy), P(150, 40 + hy) };
                        using (SolidBrush body = new SolidBrush(pal.Body))
                        using (SolidBrush inner = new SolidBrush(pal.InnerEar))
                        {
                            g.FillPolygon(body, fl); g.DrawPolygon(ol, fl);
                            g.FillPolygon(body, fr); g.DrawPolygon(ol, fr);
                            g.FillPolygon(inner, fl2); g.FillPolygon(inner, fr2);
                        }
                    }
                    else
                    {
                    // (ujung telinga jangan di atas y=14, nanti terpotong kanvas)
                    PointF[] le = { P(fox ? 76 : 78, (fox ? 64 : 62) + hy), P(fox ? 82 : 86, 14 + hy), P(fox ? 116 : 120, (fox ? 38 : 40) + hy) };
                    PointF[] re = { P(fox ? 184 : 182, (fox ? 64 : 62) + hy), P(fox ? 178 : 174, 14 + hy), P(fox ? 144 : 140, (fox ? 38 : 40) + hy) };
                    PointF[] le2 = { P(88, (fox ? 54 : 52) + hy), P(fox ? 86 : 91, (fox ? 24 : 27) + hy), P(fox ? 108 : 110, 42 + hy) };
                    PointF[] re2 = { P(172, (fox ? 54 : 52) + hy), P(fox ? 174 : 169, (fox ? 24 : 27) + hy), P(fox ? 152 : 150, 42 + hy) };
                    using (SolidBrush body = new SolidBrush(pal.Body))
                    using (SolidBrush inner = new SolidBrush(pal.InnerEar))
                    {
                        g.FillPolygon(body, le); g.DrawPolygon(ol, le);
                        g.FillPolygon(body, re); g.DrawPolygon(ol, re);
                        g.FillPolygon(inner, le2); g.FillPolygon(inner, re2);
                    }
                    }
                }

                FillDrawEllipse(g, pal.Body, ol, 70, 30 + hy, 120, 96);
                if (pal.Kind > 0) // pipi/moncong putih
                {
                    FillDrawEllipse(g, pal.Belly, null, 76, 84 + hy, 42, 34);
                    FillDrawEllipse(g, pal.Belly, null, 142, 84 + hy, 42, 34);
                    FillDrawEllipse(g, pal.Belly, null, 108, 92 + hy, 44, 30);
                }

                if (pal.Stripes)
                {
                    using (Pen s = RoundPen(pal.Stripe, 4f))
                    {
                        g.DrawLine(s, 121, 37 + hy, 123, 48 + hy);
                        g.DrawLine(s, 130, 35 + hy, 130, 49 + hy);
                        g.DrawLine(s, 139, 37 + hy, 137, 48 + hy);
                        g.DrawLine(s, 73, 76 + hy, 83, 78 + hy);
                        g.DrawLine(s, 73, 85 + hy, 81, 86 + hy);
                        g.DrawLine(s, 187, 76 + hy, 177, 78 + hy);
                        g.DrawLine(s, 187, 85 + hy, 179, 86 + hy);
                    }
                }

                // cahaya layar di wajah
                if (f.Glow != Color.Empty)
                    using (SolidBrush gb = new SolidBrush(f.Glow)) g.FillEllipse(gb, 70, 30 + hy, 120, 96);

                // wajah sedikit menoleh ke arah yang dilirik
                GraphicsState turn = g.Save();
                g.TranslateTransform(f.LookX * 2.2f, f.Look * 0.9f);

                using (SolidBrush blush = new SolidBrush(Color.FromArgb(90, 255, 120, 140)))
                {
                    g.FillEllipse(blush, 86, 92 + hy, 18, 9);
                    g.FillEllipse(blush, 156, 92 + hy, 18, 9);
                }

                int eyes = f.Eyes == 0 && f.Sleepy ? 3 : f.Eyes;
                DrawEye(g, 108, 80 + hy, eyes, f.LookX, f.Look, f.Big);
                DrawEye(g, 152, 80 + hy, eyes, f.LookX, f.Look, f.Big);

                if (f.Brows) // alis serius
                {
                    g.DrawLine(ol, 97, 63 + hy, 115, 69 + hy);
                    g.DrawLine(ol, 163, 63 + hy, 145, 69 + hy);
                }

                if (f.Shades) DrawShades(g, hy); // Jumat sore: kacamata hitam menggantikan kacamata biasa
                else if (f.Glasses)
                {
                    using (Pen gp = RoundPen(Palette.C(0x2B2B2B), 2.5f))
                    using (SolidBrush lens = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
                    {
                        g.FillEllipse(lens, 97, 69 + hy, 22, 22);
                        g.FillEllipse(lens, 141, 69 + hy, 22, 22);
                        g.DrawEllipse(gp, 97, 69 + hy, 22, 22);
                        g.DrawEllipse(gp, 141, 69 + hy, 22, 22);
                        g.DrawLine(gp, 119, 79 + hy, 141, 79 + hy);
                        g.DrawLine(gp, 97, 77 + hy, 76, 72 + hy);
                        g.DrawLine(gp, 163, 77 + hy, 184, 72 + hy);
                    }
                }

                if (pal.Kind == 2)
                {
                    // fox: hidung hitam lonjong + kilap kecil
                    using (SolidBrush nose = new SolidBrush(Palette.C(0x1C1412))) g.FillEllipse(nose, 124, 92 + hy, 12, 8);
                    using (SolidBrush hl = new SolidBrush(Color.FromArgb(160, 255, 255, 255))) g.FillEllipse(hl, 127, 93.5f + hy, 3.5f, 2.2f);
                }
                else
                    using (SolidBrush nose = new SolidBrush(Palette.C(0xE8838F)))
                    {
                        float ns = pal.Kind == 1 ? 3.5f : 5f; // hamster: hidung lebih kecil
                        PointF[] n = { P(130 - ns, 94 + hy), P(130 + ns, 94 + hy), P(130, 94 + ns * 1.2f + hy) };
                        g.FillPolygon(nose, n);
                    }

                if (f.Tongue)
                    using (SolidBrush tg = new SolidBrush(Palette.C(0xF07A8C))) g.FillEllipse(tg, 131, 99 + hy, 6, 8);

                if (f.Yawn > 0.05f) // menguap: mulut terbuka lebar + lidah
                {
                    float mw = 7 + f.Yawn * 9, mh = 7 + f.Yawn * 13;
                    using (SolidBrush mo = new SolidBrush(Palette.C(0x5A2A2A))) g.FillEllipse(mo, 130 - mw / 2, 98 + hy, mw, mh);
                    using (SolidBrush tg = new SolidBrush(Palette.C(0xF07A8C))) g.FillEllipse(tg, 130 - mw / 3, 98 + hy + mh * 0.55f, mw * 0.66f, mh * 0.4f);
                    using (Pen mp = RoundPen(pal.Outline, 2f)) g.DrawEllipse(mp, 130 - mw / 2, 98 + hy, mw, mh);
                }
                else if (f.MouthO)
                    using (SolidBrush mo = new SolidBrush(Palette.C(0x5A2A2A))) g.FillEllipse(mo, 126.5f, 98 + hy, 7, 7);
                else if (pal.Kind == 1)
                {
                    // hamster: mulut "Y" kecil + dua gigi depan (naik-turun waktu ngunyah)
                    GraphicsState ms = g.Save();
                    g.TranslateTransform(0, f.Munch * 1.6f);
                    using (Pen o = RoundPen(Color.FromArgb(110, pal.Outline), 0.9f))
                        for (int i = 0; i < 2; i++) // dua gigi mungil membulat
                            using (GraphicsPath tp = RoundRect(128 + i * 2.2f, 100.5f + hy, 2.2f, 3.2f, 1f))
                            {
                                g.FillPath(Brushes.White, tp);
                                g.DrawPath(o, tp);
                            }
                    using (Pen m = RoundPen(pal.Outline, 1.8f))
                    {
                        g.DrawLine(m, 130, 98 + hy, 130, 101 + hy);
                        g.DrawArc(m, 124, 96 + hy, 6, 5, 0, 180);
                        g.DrawArc(m, 130, 96 + hy, 6, 5, 0, 180);
                    }
                    g.Restore(ms);
                }
                else
                    using (Pen m = RoundPen(pal.Outline, 2.2f))
                    {
                        g.DrawArc(m, 123, 96 + hy, 7, 7, 0, 180);
                        g.DrawArc(m, 130, 96 + hy, 7, 7, 0, 180);
                    }

                // kumis per hewan: kucing panjang, fox lebih pendek, hamster pendek & tipis dekat hidung
                float wx = pal.Kind == 1 ? 112 : pal.Kind == 2 ? 102 : 98;   // pangkal (sisi kiri)
                float wl = pal.Kind == 1 ? 18 : pal.Kind == 2 ? 24 : 34;     // panjang
                using (Pen w = RoundPen(Color.FromArgb(pal.Kind == 1 ? 120 : 170, pal.Outline), pal.Kind == 1 ? 1.1f : pal.Kind == 2 ? 1.4f : 1.6f))
                {
                    g.DrawLine(w, wx, 96 + hy, wx - wl, 91 + hy);
                    g.DrawLine(w, wx, 101 + hy, wx - wl, 104 + hy);
                    g.DrawLine(w, 260 - wx, 96 + hy, 260 - wx + wl, 91 + hy);
                    g.DrawLine(w, 260 - wx, 101 + hy, 260 - wx + wl, 104 + hy);
                }

                g.Restore(turn);

                if (f.Headphones)
                {
                    using (Pen band = RoundPen(Palette.C(0x2D2D35), 7f)) g.DrawArc(band, 66, 22 + hy, 128, 100, 195, 150);
                    using (GraphicsPath l = RoundRect(57, 62 + hy, 18, 32, 7)) FillDrawPath(g, l, Palette.C(0xFF5A7A), Palette.C(0x2D2D35), 2.5f);
                    using (GraphicsPath r = RoundRect(185, 62 + hy, 18, 32, 7)) FillDrawPath(g, r, Palette.C(0xFF5A7A), Palette.C(0x2D2D35), 2.5f);
                }

                if (f.PartyHat) DrawPartyHat(g, hy); // ultah: topi pesta menggantikan topi tidur
                else if (f.NightCap) DrawNightCap(g, hy);
            }
        }

        // topi tidur biru bergaris dengan pompom, miring ke kanan
        void DrawPartyHat(Graphics g, float hy)
        {
            // kerucut miring ke kanan, belang warna-warni, pompom di ujung (ujung jangan di atas y=14)
            using (GraphicsPath cone = new GraphicsPath())
            {
                cone.AddPolygon(new PointF[] { P(112, 46 + hy), P(158, 38 + hy), P(166, 16 + hy) });
                FillDrawPath(g, cone, Palette.C(0x5BC0EB), Palette.C(0x23607A), 2.5f);
                GraphicsState s = g.Save();
                g.SetClip(cone);
                int[] cols = { 0xFFC83D, 0xFF5C8A };
                for (int i = 0; i < 5; i++)
                    using (Pen st = new Pen(Palette.C(cols[i % 2]), 4f)) g.DrawLine(st, 100 + i * 14, 60 + hy, 130 + i * 14, 10 + hy);
                g.Restore(s);
                using (Pen ol = RoundPen(Palette.C(0x23607A), 2.5f)) g.DrawPath(ol, cone);
            }
            using (Pen ol = RoundPen(Palette.C(0xB5546E), 2f))
                FillDrawEllipse(g, Palette.C(0xFF8FB1), ol, 159, 9 + hy, 14, 14);
        }

        // kue ultah di meja (menggantikan kopi pagi), lilinnya berkedip
        void DrawCake(Graphics g, float t)
        {
            using (GraphicsPath b = RoundRect(10, 130, 44, 21, 5))
                FillDrawPath(g, b, Palette.C(0xFFD1DC), Palette.C(0xB5546E), 2.2f);
            using (GraphicsPath top = new GraphicsPath())
            {
                top.AddArc(10, 125, 44, 12, 180, 180);
                top.AddLine(54, 131, 54, 135);
                for (int i = 0; i < 4; i++) top.AddArc(43 - i * 11, 130, 11, 10, 0, 180); // lelehan krim
                top.AddLine(10, 135, 10, 131);
                FillDrawPath(g, top, Palette.C(0xFFFFFF), Palette.C(0xB5546E), 2f);
            }
            int[] dots = { 0xFF5C8A, 0x5BC0EB, 0xFFC83D, 0x9BE564 };
            for (int i = 0; i < 4; i++)
                using (SolidBrush d = new SolidBrush(Palette.C(dots[i]))) g.FillEllipse(d, 15 + i * 10, 143, 4, 4);
            using (GraphicsPath c = RoundRect(29, 112, 6, 16, 2))
                FillDrawPath(g, c, Palette.C(0x5BC0EB), Palette.C(0x23607A), 1.5f);
            float fl = (float)Math.Sin(t * 12) * 1.2f;
            using (SolidBrush o = new SolidBrush(Palette.C(0xFFB13D))) g.FillEllipse(o, 28.5f + fl * 0.3f, 101 - fl, 7, 11 + fl);
            using (SolidBrush y = new SolidBrush(Palette.C(0xFFF3A0))) g.FillEllipse(y, 30.3f, 105, 3.4f, 6);
        }

        void DrawNightCap(Graphics g, float hy)
        {
            using (GraphicsPath cap = new GraphicsPath())
            {
                cap.AddBezier(94, 46 + hy, 110, 22 + hy, 150, 8 + hy, 196, 20 + hy);
                cap.AddBezier(196, 20 + hy, 180, 30 + hy, 168, 40 + hy, 166, 48 + hy);
                cap.AddBezier(166, 48 + hy, 140, 38 + hy, 116, 38 + hy, 94, 46 + hy);
                FillDrawPath(g, cap, Palette.C(0x5B7FDB), Palette.C(0x2B3F7A), 2.5f);
                GraphicsState s = g.Save();
                g.SetClip(cap);
                using (Pen st = new Pen(Palette.C(0xDCE6FF), 5f))
                    for (int i = 0; i < 4; i++) g.DrawLine(st, 112 + i * 22, 50 + hy, 128 + i * 22, 6 + hy);
                g.Restore(s);
            }
            using (GraphicsPath brim = RoundRect(90, 40 + hy, 80, 12, 6))
                FillDrawPath(g, brim, Palette.C(0xF4F6FB), Palette.C(0x2B3F7A), 2.2f);
            using (Pen ol = RoundPen(Palette.C(0x2B3F7A), 2f))
                FillDrawEllipse(g, Palette.C(0xFFF5D6), ol, 190, 13 + hy, 15, 15);
        }

        void DrawEye(Graphics g, float cx, float cy, int state, float lookX, float look, bool big)
        {
            if (state == 0)
            {
                // bola mata ikut geser sedikit, pupil & kilau geser lebih jauh
                cx += lookX * 0.8f; cy += look * 0.4f;
                float ew = big ? 15.5f : 13f, eh = big ? 19.5f : 17f;
                using (SolidBrush e = new SolidBrush(pal.Eye)) g.FillEllipse(e, cx - ew / 2, cy - eh / 2, ew, eh);
                float px = cx + lookX * 1.2f, py = cy + look * 1.1f;
                if (pal.Pupil)
                {
                    float pw = big ? 7f : 4f; // pupil melebar saat berburu
                    using (SolidBrush p = new SolidBrush(Palette.C(0x1A1A1A))) g.FillEllipse(p, px - pw / 2, py - 6.5f, pw, 13);
                }
                using (SolidBrush w = new SolidBrush(Color.White))
                {
                    float hs = big ? 6f : 5f;
                    g.FillEllipse(w, px - 3.5f, py - 7f, hs, hs);
                    g.FillEllipse(w, px + 1.5f, py + 1.5f, 2.5f, 2.5f);
                }
                return;
            }
            if (state == 1) // merem / tidur
            {
                using (Pen p = RoundPen(pal.Outline, 3f)) g.DrawArc(p, cx - 7, cy - 4, 14, 10, 20, 140);
                return;
            }
            if (state == 2) // senang ^ ^
            {
                using (Pen p = RoundPen(pal.Outline, 3f)) g.DrawArc(p, cx - 7, cy - 3, 14, 12, 200, 140);
                return;
            }
            if (state == 3) // sayu: setengah merem
            {
                using (SolidBrush e = new SolidBrush(pal.Eye)) g.FillPie(e, cx - 6.5f, cy - 6f, 13, 14, 0, 180);
                using (SolidBrush w = new SolidBrush(Color.White)) g.FillEllipse(w, cx - 3f, cy + 0.5f, 3.5f, 3.5f);
                using (Pen lid = RoundPen(pal.Outline, 3f)) g.DrawLine(lid, cx - 8, cy + 0.5f, cx + 8, cy + 0.5f);
            }
        }

        void DrawArm(Graphics g, PointF shoulder, PointF paw)
        {
            using (Pen a = RoundPen(pal.Outline, 19)) g.DrawLine(a, shoulder, paw);
            using (Pen b = RoundPen(pal.Body, 14)) g.DrawLine(b, shoulder, paw);
        }

        void DrawPaw(Graphics g, PointF c, bool pads, bool impact)
        {
            using (Pen ol = RoundPen(pal.Outline, 2.5f))
                FillDrawEllipse(g, pal.Body, ol, c.X - 11, c.Y - 8.5f, 22, 17);

            if (pads) // telapak kelihatan ("toe beans")
            {
                using (SolidBrush pad = new SolidBrush(Palette.C(0xF29BA8)))
                {
                    g.FillEllipse(pad, c.X - 4.5f, c.Y - 0.5f, 9, 6.5f);
                    g.FillEllipse(pad, c.X - 8f, c.Y - 5.5f, 4, 4);
                    g.FillEllipse(pad, c.X - 2f, c.Y - 7f, 4, 4);
                    g.FillEllipse(pad, c.X + 4f, c.Y - 5.5f, 4, 4);
                }
                return;
            }
            using (Pen toe = RoundPen(pal.Outline, 1.8f))
            {
                g.DrawLine(toe, c.X - 3.5f, c.Y + 1, c.X - 3.5f, c.Y + 6);
                g.DrawLine(toe, c.X + 3.5f, c.Y + 1, c.X + 3.5f, c.Y + 6);
            }
            if (impact)
            {
                using (Pen fx = RoundPen(Color.FromArgb(200, pal.Outline), 2f))
                {
                    g.DrawLine(fx, c.X - 15, c.Y + 2, c.X - 20, c.Y - 2);
                    g.DrawLine(fx, c.X + 15, c.Y + 2, c.X + 20, c.Y - 2);
                    g.DrawLine(fx, c.X, c.Y - 12, c.X, c.Y - 17);
                }
            }
        }

        // ---------------------------------------------------------
        //  GAMBAR: kucing di meja  (kanvas 260 x 200)
        // ---------------------------------------------------------
        void DrawHome(Graphics g, DateTime now, float t, bool sleeping)
        {
            bool cat = !away;
            float breathe = (float)Math.Sin(t * 2.2) * 1.2f;
            float hy = (sleeping ? 5f : 0f) - breathe * 0.6f;
            if (music && !sleeping) hy += (float)Math.Sin(t * 5) * 2.2f;
            if (now < landUntil) hy -= (float)((landUntil - now).TotalMilliseconds / 300.0 * 10);
            bool fast = recent.Count >= 6;
            bool petting = now < petUntil;
            int clock = Clock(now);
            float stretch = Pulse(stretchStart, StretchDur, now);  // ngulet
            float yawn = Pulse(yawnStart, YawnDur, now);           // menguap
            hy -= stretch * 4f;

            // sambutan: lompat-lompat (badan & kepala naik bareng, meja tetap)
            float wp = (float)((now - welcomeStart).TotalSeconds / WelcomeDur);
            bool welcome = cat && !sleeping && wp >= 0 && wp < 1;
            float jump = welcome ? (float)Math.Abs(Math.Sin(wp * Math.PI * 7)) * 14f * (1 - wp * 0.5f) : 0f;
            breathe += jump; hy -= jump;
            cheer = welcome ? Math.Min(1f, Math.Min(wp, 1 - wp) * 8f) : 0f; cheerT = t;
            bool panic = cat && !sleeping && !welcome && recent.Count >= 7; // ngetik super cepat (>=7 tombol/detik ~ 84 WPM)

            // siklus makan popcorn (0 = tangan di ember, 1 = di mulut)
            float eat = 0f;
            if (act == Act.Nonton)
            {
                float p = (t % 4.5f) / 4.5f;
                eat = p < 0.12f ? p / 0.12f : p < 0.32f ? 1f : p < 0.44f ? 1f - (p - 0.32f) / 0.12f : 0f;
            }

            if (cat)
            {
                // ekor
                float sway = sleeping ? (float)Math.Sin(t * 0.8) * 3f : (float)Math.Sin(t * (welcome ? 14 : hunting ? 9 : fast || act == Act.Game ? 6 : 2.5)) * 9f;
                PointF p0 = P(186, 160), p1 = P(232, 158), p2 = P(236 + sway, 118), p3 = P(220 + sway * 1.3f, 88);
                DrawTail(g, p0, p1, p2, p3, 17);

                using (Pen ol = RoundPen(pal.Outline, 3f)) FillDrawEllipse(g, pal.Body, ol, 58, 90 - breathe, 144, 112);
                FillDrawEllipse(g, pal.Belly, null, 98, 122 - breathe, 64, 56);

                Face f = new Face();
                f.Eyes = (sleeping || (now < blinkEnd && !hunting)) ? 1 : 0;
                f.LookX = lookX * 2.5f;
                f.Look = lookY * 2.5f;
                f.Big = hunting;
                f.Headphones = music;
                if (act == Act.Laptop) { f.Glasses = true; f.Glow = Color.FromArgb(38, 120, 180, 255); }
                if (act == Act.Game) { f.Brows = true; f.Tongue = true; }
                if (act == Act.Nonton) { f.Glow = Hue(t * 50, 42); f.MouthO = eat > 0.85f; }
                if (petting || now < caughtUntil) f.Eyes = 2;
                f.Yawn = yawn;
                if (yawn > 0.3f) f.Eyes = 1;
                f.Sleepy = IsLarut(clock) && !hunting;
                f.NightCap = IsMalam(clock);
                if (pal.Kind == 1 && !sleeping && !hunting && yawn < 0.05f)
                {
                    // hamster ngemil: tiap 18 dtk (7 dtk saat makan siang) ngunyah 3 dtk, juga habis makan popcorn
                    float cyc = IsSiang(clock) ? 7f : 18f;
                    if (t % cyc < 3f || (act == Act.Nonton && eat > 0.85f)) Chew(f, t);
                }
                f.Shades = JumatSore(now);
                f.PartyHat = IsUltah(now);
                if (panic) { f.Big = true; f.Brows = true; f.MouthO = true; f.Puff = 0; f.Munch = 0; f.Shades = false; } // mata melotot harus kelihatan
                if (welcome) { f.Eyes = 2; f.Yawn = 0.45f; f.Puff = 0; f.Munch = 0; f.MouthO = false; } // ^o^
                DrawHead(g, hy, f);
            }

            DrawDesk(g);
            if (IsUltah(now)) DrawCake(g, t);                         // kue ulang tahun
            else if (IsPagi(clock)) DrawMug(g, t);                     // kopi pagi
            if (act != Act.Nonton) DrawFish(g, IsSiang(clock));        // camilan kecil; penuh saat makan siang (ikan / biji / beri)

            PointF ls = P(96, 128 - breathe), rs = P(164, 128 - breathe);
            float swipe = SwipeK(now);
            switch (act)
            {
                case Act.Ngetik:
                    DrawKeyboard(g, now);
                    if (cat)
                    {
                        PointF lp = Lerp(P(90, 112), P(101, 142), leftT), rp = Lerp(P(170, 112), P(159, 142), rightT);
                        ApplySwipe(now, swipe, ls, rs, ref lp, ref rp);
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, leftT < 0.5f || stretch > 0, now < leftUntil);
                        DrawPaw(g, rp, rightT < 0.5f || stretch > 0, now < rightUntil);
                    }
                    break;

                case Act.Laptop:
                    if (cat)
                    {
                        PointF lp = Lerp(P(92, 103), P(101, 140), leftT), rp = Lerp(P(168, 103), P(159, 140), rightT);
                        ApplySwipe(now, swipe, ls, rs, ref lp, ref rp);
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, true, false);
                        DrawPaw(g, rp, true, false);
                    }
                    DrawLaptop(g);
                    break;

                case Act.Nonton:
                    DrawSoda(g);
                    DrawBucket(g);
                    if (cat)
                    {
                        PointF lp = P(108, 129), rp = Lerp(P(152, 129), P(138, 104 + hy), eat);
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, stretch > 0, false);
                        DrawPaw(g, rp, stretch > 0, false);
                        if (eat > 0.25f && eat < 0.95f && stretch == 0) DrawPopcorn(g, rp.X - 4, rp.Y - 13);
                    }
                    break;

                case Act.Game:
                    {
                        PointF lp = P(99, 145 + leftT * 4), rp = P(161, 145 + rightT * 4);
                        StretchPaws(stretch, ref lp, ref rp);
                        if (cat) { DrawArm(g, ls, lp); DrawArm(g, rs, rp); }
                        DrawGamepad(g, now);
                        if (cat)
                        {
                            DrawPaw(g, lp, stretch > 0, false);
                            DrawPaw(g, rp, stretch > 0, false);
                        }
                    }
                    break;
            }

            if (!cat) return;

            if (sleeping) DrawZzz(g, t, 184, 46);

            if (music && !sleeping)
            {
                for (int i = 0; i < 2; i++)
                {
                    float ph = (t * 0.45f + i * 0.5f) % 1f;
                    int alpha = (int)(255 * Math.Sin(ph * Math.PI));
                    float x = i == 0 ? 44 - ph * 18 : 202 + ph * 18;
                    Glyph(g, i == 0 ? "♪" : "♫", 16, Color.FromArgb(alpha, 0xFF, 0x5A, 0x7A), x, 66 - ph * 50);
                }
            }

            if (act == Act.Game && fast) // keringat kalau lagi seru
            {
                using (SolidBrush sw = new SolidBrush(Color.FromArgb(220, 120, 200, 255)))
                using (GraphicsPath d = new GraphicsPath())
                {
                    d.AddBezier(188, 46 + hy, 182, 56 + hy, 182, 62 + hy, 188, 62 + hy);
                    d.AddBezier(188, 62 + hy, 194, 62 + hy, 194, 56 + hy, 188, 46 + hy);
                    g.FillPath(sw, d);
                }
            }

            if (petting) DrawHearts(g, now, 100, 40);
            if (welcome) DrawWelcome(g, wp, hy);
            if (panic) DrawPanic(g, t, hy);

            if (now < alertUntil) Glyph(g, "!", 26, Palette.C(0xFF5A5A), 186, 4 + hy);   // eh, ada sesuatu!

            if (now < caughtUntil) // ketangkep!
            {
                float k = (float)((caughtUntil - now).TotalSeconds / 0.9);
                Color c = Color.FromArgb((int)(255 * k), 0xFF, 0xC8, 0x3D);
                for (int i = 0; i < 3; i++)
                {
                    double a = i * 2.1 + (1 - k) * 2;
                    float r = 10 + (1 - k) * 14;
                    Glyph(g, "✦", 12 + i * 2, c, caughtAt.X - 7 + (float)Math.Cos(a) * r, caughtAt.Y - 10 + (float)Math.Sin(a) * r);
                }
            }
        }

        // ngulet: kedua tangan diangkat tinggi di samping kepala
        // efek sambutan: konfeti jatuh + hati meledak keluar dari kepala
        void DrawWelcome(Graphics g, float wp, float hy)
        {
            int[] cols = { 0xFF5C8A, 0xFFC83D, 0x5BC0EB, 0x9BE564, 0xB28DFF };
            Random r = new Random(7); // posisi konfeti tetap tiap frame
            int fade = (int)(255 * Math.Min(1.0, (1 - wp) * 3));
            for (int i = 0; i < 22; i++)
            {
                float x0 = (float)r.NextDouble() * 260, sp = 0.7f + (float)r.NextDouble() * 0.6f, ph = (float)r.NextDouble();
                float y = -10 + (wp * sp * 1.4f + ph * 0.3f) * 200;
                float x = x0 + (float)Math.Sin(wp * 12 + i) * 8;
                GraphicsState s = g.Save();
                g.TranslateTransform(x, y); g.RotateTransform(wp * 720 * (i % 2 == 0 ? 1 : -1) + i * 30);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(fade, Palette.C(cols[i % cols.Length])))) g.FillRectangle(b, -3, -1.5f, 6, 3);
                g.Restore(s);
            }
            float k = Math.Min(1f, wp * 2.5f);
            for (int i = 0; i < 6; i++)
            {
                double ang = -Math.PI / 2 + (i - 2.5) * 0.45;
                float rr = 30 + k * 70;
                Glyph(g, "♥", 14 + (i % 3) * 4, Color.FromArgb((int)(255 * (1 - wp)), 0xFF, 0x5C, 0x8A),
                      122 + (float)Math.Cos(ang) * rr, 60 + hy + (float)Math.Sin(ang) * rr * 0.8f);
            }
        }

        // efek panik: keringat bercucuran + garis cepat di samping tangan
        void DrawPanic(Graphics g, float t, float hy)
        {
            float[] xs = { 188, 72, 198 };
            for (int i = 0; i < 3; i++)
            {
                float ph = (t * 1.6f + i / 3f) % 1f, x = xs[i], y = 40 + hy + ph * 26;
                using (SolidBrush sw = new SolidBrush(Color.FromArgb((int)(220 * (1 - ph)), 120, 200, 255)))
                using (GraphicsPath d = new GraphicsPath())
                {
                    d.AddBezier(x, y, x - 6, y + 10, x - 6, y + 16, x, y + 16);
                    d.AddBezier(x, y + 16, x + 6, y + 16, x + 6, y + 10, x, y);
                    g.FillPath(sw, d);
                }
            }
            using (Pen sp = RoundPen(Color.FromArgb(200, pal.Outline), 2.5f))
                for (int i = 0; i < 3; i++)
                {
                    float o = (t * 30 + i * 7) % 6, y = 100 + i * 9;
                    g.DrawLine(sp, 38 - o, y, 52 - o, y);
                    g.DrawLine(sp, 222 + o, y, 208 + o, y);
                }
        }

        void DrawShades(Graphics g, float hy)
        {
            using (SolidBrush lens = new SolidBrush(Palette.C(0x1E1E24)))
            using (Pen fr = RoundPen(Palette.C(0x111111), 2.5f))
            using (Pen hl = RoundPen(Color.FromArgb(150, 255, 255, 255), 2f))
            {
                using (GraphicsPath l = RoundRect(94, 69 + hy, 28, 20, 7)) { g.FillPath(lens, l); g.DrawPath(fr, l); }
                using (GraphicsPath rr = RoundRect(138, 69 + hy, 28, 20, 7)) { g.FillPath(lens, rr); g.DrawPath(fr, rr); }
                g.DrawLine(fr, 122, 76 + hy, 138, 76 + hy);
                g.DrawLine(fr, 94, 75 + hy, 76, 71 + hy);
                g.DrawLine(fr, 166, 75 + hy, 184, 71 + hy);
                g.DrawLine(hl, 99, 74 + hy, 106, 74 + hy);
                g.DrawLine(hl, 143, 74 + hy, 150, 74 + hy);
            }
        }

        static void StretchPaws(float k, ref PointF lp, ref PointF rp)
        {
            if (cheer > 0f) // sambutan: dua tangan melambai di atas kepala
            {
                float wv = (float)Math.Sin(cheerT * 16) * 10f;
                lp = Lerp(lp, P(66 + wv, 44), cheer);
                rp = Lerp(rp, P(194 - wv, 44), cheer);
            }
            if (k <= 0f) return;
            lp = Lerp(lp, P(46, 50), k);
            rp = Lerp(rp, P(214, 50), k);
        }

        void DrawMug(Graphics g, float t)
        {
            for (int i = 0; i < 2; i++) // uap kopi
            {
                float ph = (t * 0.6f + i * 0.5f) % 1f;
                int alpha = (int)(170 * Math.Sin(ph * Math.PI));
                float x = 25 + i * 8, y = 124 - ph * 16, sw = (float)Math.Sin(t * 3 + i) * 2.5f;
                using (Pen s = RoundPen(Color.FromArgb(alpha, 170, 170, 170), 2.2f))
                    g.DrawCurve(s, new PointF[] { P(x, y), P(x + sw, y - 5), P(x - sw, y - 10) });
            }
            using (Pen h = RoundPen(Palette.C(0x7A2E1E), 3.5f)) g.DrawEllipse(h, 35, 133, 11, 11);
            using (GraphicsPath mug = RoundRect(17, 128, 23, 23, 4))
                FillDrawPath(g, mug, Palette.C(0xE76F51), Palette.C(0x7A2E1E), 2.2f);
            using (SolidBrush cof = new SolidBrush(Palette.C(0x6F4E37))) g.FillEllipse(cof, 19, 127, 19, 5);
            using (Pen hl = RoundPen(Color.FromArgb(120, 255, 255, 255), 2f)) g.DrawLine(hl, 21, 134, 21, 145);
        }

        // bekal makan siang per hewan: kucing = ikan, hamster = biji bunga matahari, fox = buah beri
        void DrawFish(Graphics g, bool full)
        {
            using (Pen o = new Pen(Palette.C(0x9A9A9A), 1.5f)) FillDrawEllipse(g, Palette.C(0xF4F4F4), o, 198, 145, 54, 11);
            if (pal.Kind == 1) { DrawSeeds(g, full ? 7 : 3); return; }
            if (pal.Kind == 2) { DrawBerries(g, full ? 7 : 3); return; }
            GraphicsState st = g.Save();
            if (!full) { g.TranslateTransform(225, 146); g.ScaleTransform(0.6f, 0.6f); g.TranslateTransform(-225, -146); } // ikan kecil
            PointF[] tail = { P(232, 145), P(246, 137), P(244, 152) };
            using (SolidBrush fb = new SolidBrush(Palette.C(0x8EC5FF)))
            using (Pen fo = RoundPen(Palette.C(0x3E6E9A), 2f))
            {
                g.FillPolygon(fb, tail); g.DrawPolygon(fo, tail);
                FillDrawEllipse(g, Palette.C(0x8EC5FF), fo, 204, 138, 32, 13);
                g.DrawArc(fo, 220, 140, 6, 9, 300, 120);
            }
            using (SolidBrush eye = new SolidBrush(Palette.C(0x1A1A1A))) g.FillEllipse(eye, 209, 141.5f, 3.5f, 3.5f);
            g.Restore(st);
        }

        void DrawSeeds(Graphics g, int count)
        {
            // tumpukan biji bunga matahari: lonjong hitam bergaris putih
            float[,] s = { { 206, 141, -20 }, { 216, 139, 15 }, { 226, 141, -10 }, { 236, 140, 25 }, { 211, 135, 30 }, { 222, 133, -25 }, { 231, 135, 5 } };
            using (SolidBrush b = new SolidBrush(Palette.C(0x2B2622)))
            using (Pen w = RoundPen(Palette.C(0xE8E2D6), 1.2f))
                for (int i = 0; i < Math.Min(count, s.GetLength(0)); i++)
                {
                    GraphicsState st = g.Save();
                    g.TranslateTransform(s[i, 0], s[i, 1]); g.RotateTransform(s[i, 2]);
                    g.FillEllipse(b, -6, -3.5f, 12, 7);
                    g.DrawLine(w, -4, 0, 4, 0);
                    g.Restore(st);
                }
        }

        void DrawBerries(Graphics g, int count)
        {
            // buah beri merah & biru + sehelai daun
            float[,] b = { { 206, 140, 0 }, { 217, 138, 1 }, { 228, 140, 0 }, { 239, 141, 1 }, { 212, 131, 1 }, { 223, 130, 0 }, { 233, 132, 0 } };
            if (count > 4) using (SolidBrush leaf = new SolidBrush(Palette.C(0x5FAE5A))) g.FillEllipse(leaf, 228, 122, 18, 8);
            for (int i = 0; i < Math.Min(count, b.GetLength(0)); i++)
            {
                bool blue = b[i, 2] > 0;
                using (Pen o = RoundPen(Palette.C(blue ? 0x2C3A78 : 0x8A1E2A), 1.5f))
                    FillDrawEllipse(g, Palette.C(blue ? 0x4E64C8 : 0xE0384E), o, b[i, 0] - 5.5f, b[i, 1] - 5.5f, 11, 11);
                using (SolidBrush hl = new SolidBrush(Color.FromArgb(170, 255, 255, 255))) g.FillEllipse(hl, b[i, 0] - 3, b[i, 1] - 3.5f, 3, 3);
            }
        }

        // tangan mencakar ke arah kursor; kalau pas kena -> "ketangkep"
        void ApplySwipe(DateTime now, float swipe, PointF ls, PointF rs, ref PointF lp, ref PointF rp)
        {
            if (swipe <= 0f) return;
            PointF reach;
            if (swipeRight) { reach = Reach(rs, swipeTarget); rp = Lerp(rp, reach, swipe); }
            else { reach = Reach(ls, swipeTarget); lp = Lerp(lp, reach, swipe); }

            float dx = reach.X - swipeTarget.X, dy = reach.Y - swipeTarget.Y;
            if (swipe > 0.9f && dx * dx + dy * dy < 22 * 22 && now >= caughtUntil)
            {
                caughtUntil = now.AddSeconds(0.9);
                caughtAt = reach;
            }
        }

        void DrawZzz(Graphics g, float t, float x0, float y0)
        {
            for (int i = 0; i < 3; i++)
            {
                float ph = (t * 0.5f + i / 3f) % 1f;
                int alpha = (int)(255 * Math.Sin(ph * Math.PI));
                using (Font f = new Font("Segoe UI", 10 + ph * 9, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, pal.Outline)))
                    g.DrawString("z", f, b, x0 + ph * 30, y0 - ph * 40);
            }
        }

        void DrawHearts(Graphics g, DateTime now, float x0, float y0)
        {
            float ph = 1f - (float)((petUntil - now).TotalSeconds / 1.6);
            int alpha = (int)(255 * Math.Max(0, 1 - ph));
            for (int i = 0; i < 3; i++)
                Glyph(g, "♥", 16 + i * 2, Color.FromArgb(alpha, 0xFF, 0x5C, 0x8A), x0 + i * 26, y0 - ph * 30 - (i == 1 ? 8 : 0));
        }

        void DrawDesk(Graphics g)
        {
            using (GraphicsPath desk = RoundRect(6, 150, 248, 46, 10))
            {
                using (SolidBrush b = new SolidBrush(Palette.C(0x8B5E3C))) g.FillPath(b, desk);
                using (SolidBrush top = new SolidBrush(Palette.C(0xA8744D))) g.FillRectangle(top, 9, 151.5f, 242, 7);
                using (Pen o = RoundPen(Palette.C(0x4E3220), 2.5f)) g.DrawPath(o, desk);
            }

            if (cfg.Counter)
            {
                using (Font f = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 255, 236, 214)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    string txt = cfg.Total.ToString("N0", new CultureInfo("id-ID")) + " ketukan";
                    g.DrawString(txt, f, b, new RectangleF(6, 160, 248, 34), sf);
                }
            }
        }

        void DrawKeyboard(Graphics g, DateTime now)
        {
            using (GraphicsPath kb = RoundRect(64, 134, 132, 24, 5))
                FillDrawPath(g, kb, Palette.C(0x3B3F46), Palette.C(0x1F2226), 2f);
            float kw = (132 - 8 - 18) / 10f, kh = (24 - 6 - 4) / 3f;
            using (SolidBrush key = new SolidBrush(Palette.C(0xD9DDE3)))
            using (SolidBrush hot = new SolidBrush(Palette.C(0xFFD166)))
            {
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 10; c++)
                    {
                        bool lit = (r * 10 + c) == hlKey && now < hlUntil;
                        g.FillRectangle(lit ? hot : key, 68 + c * (kw + 2), 137 + r * (kh + 2), kw, kh);
                    }
            }
        }

        void DrawLaptop(Graphics g)
        {
            using (GraphicsPath bs = RoundRect(72, 148, 116, 6, 3)) FillDrawPath(g, bs, Palette.C(0x8A919C), Palette.C(0x4B515B), 1.5f);
            using (GraphicsPath lid = RoundRect(80, 113, 100, 39, 5)) FillDrawPath(g, lid, Palette.C(0xCBD1DA), Palette.C(0x5B6270), 2.5f);
            using (Pen hl = RoundPen(Color.FromArgb(150, 255, 255, 255), 2f)) g.DrawLine(hl, 86, 117, 174, 117);

            // logo tapak kucing
            using (SolidBrush lg = new SolidBrush(Palette.C(0x9AA3AF)))
            {
                g.FillEllipse(lg, 125, 132, 10, 8);
                g.FillEllipse(lg, 121, 126, 5, 5);
                g.FillEllipse(lg, 127.5f, 123.5f, 5, 5);
                g.FillEllipse(lg, 134, 126, 5, 5);
            }
            // stiker
            using (GraphicsPath st = RoundRect(86, 137, 22, 10, 3)) FillDrawPath(g, st, Palette.C(0x7AE582), Palette.C(0x3C8C4A), 1f);
            using (Font f = new Font("Consolas", 7.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(Palette.C(0x1D3B22)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString("</>", f, b, new RectangleF(86, 137, 22, 10), sf);
            }
            using (GraphicsPath st2 = RoundRect(156, 138, 14, 9, 4)) FillDrawPath(g, st2, Palette.C(0xFFB4C8), Palette.C(0xC2577A), 1f);
        }

        void DrawBucket(Graphics g)
        {
            PointF[] pts = { P(106, 120), P(154, 120), P(149, 160), P(111, 160) };
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddPolygon(pts);
                using (SolidBrush w = new SolidBrush(Palette.C(0xFFF8F0))) g.FillPath(w, gp);
                GraphicsState s = g.Save();
                g.SetClip(gp);
                using (SolidBrush r = new SolidBrush(Palette.C(0xE63946)))
                    for (int i = 0; i < 4; i++) g.FillRectangle(r, 108 + i * 12, 118, 6, 44);
                g.Restore(s);
                using (Pen o = RoundPen(Palette.C(0x7A1E26), 2.5f)) g.DrawPath(o, gp);
            }
            float[,] pc = { { 108, 113 }, { 116, 109 }, { 125, 112 }, { 133, 108 }, { 141, 112 }, { 149, 113 }, { 112, 117 }, { 121, 116 }, { 130, 115 }, { 139, 116 }, { 147, 117 } };
            for (int i = 0; i < pc.GetLength(0); i++) DrawPopcorn(g, pc[i, 0], pc[i, 1]);
        }

        static void DrawPopcorn(Graphics g, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(Palette.C(0xFFF3C4)))
            using (Pen o = new Pen(Palette.C(0xD9A84E), 1.2f))
            {
                g.FillEllipse(b, x, y, 9, 8);
                g.DrawEllipse(o, x, y, 9, 8);
            }
        }

        void DrawSoda(Graphics g)
        {
            using (Pen straw = RoundPen(Palette.C(0xFF5A7A), 2.5f)) g.DrawLine(straw, 199, 132, 206, 112);
            PointF[] cup = { P(186, 128), P(210, 128), P(207, 160), P(189, 160) };
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddPolygon(cup);
                FillDrawPath(g, gp, Palette.C(0x4CC9F0), Palette.C(0x1D5C70), 2.2f);
            }
            using (SolidBrush lid = new SolidBrush(Palette.C(0xE9F7FB))) g.FillRectangle(lid, 185, 126, 26, 4);
        }

        void DrawGamepad(Graphics g, DateTime now)
        {
            bool lit = now < hlUntil;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.FillMode = FillMode.Winding;
                gp.AddPath(RoundRect(92, 126, 76, 24, 10), false);
                gp.AddEllipse(84, 132, 30, 24);
                gp.AddEllipse(146, 132, 30, 24);
                using (Pen o = RoundPen(Palette.C(0x14151F), 5f)) g.DrawPath(o, gp);
                using (SolidBrush b = new SolidBrush(Palette.C(0x2B2D42))) g.FillPath(b, gp);
            }
            // d-pad
            using (SolidBrush d = new SolidBrush(Palette.C(0x8D99AE)))
            {
                g.FillRectangle(d, 105, 129, 6, 14);
                g.FillRectangle(d, 101, 133, 14, 6);
            }
            if (lit && hlPad >= 0)
                using (SolidBrush y = new SolidBrush(Palette.C(0xFFD166)))
                {
                    float[,] o = { { 105, 129 }, { 109, 133 }, { 105, 137 }, { 101, 133 } };
                    g.FillRectangle(y, o[hlPad, 0], o[hlPad, 1], 6, 6);
                }
            // tombol
            int[] cols = { 0x06D6A0, 0xEF476F, 0x118AB2, 0xFFD166 };
            float[,] pos = { { 154, 129 }, { 160, 135 }, { 154, 141 }, { 148, 135 } };
            for (int i = 0; i < 4; i++)
            {
                bool on = lit && i == hlBtn;
                float r = on ? 7f : 5.5f;
                using (SolidBrush b = new SolidBrush(on ? Color.White : Palette.C(cols[i])))
                    g.FillEllipse(b, pos[i, 0] + 3 - r / 2, pos[i, 1] + 3 - r / 2, r, r);
            }
            using (SolidBrush m = new SolidBrush(Palette.C(0x5C677D)))
            {
                g.FillRectangle(m, 121, 133, 7, 3);
                g.FillRectangle(m, 132, 133, 7, 3);
            }
        }

        // ---------------------------------------------------------
        //  GAMBAR: kucing jalan-jalan  (kanvas 220 x 150, menghadap kanan)
        // ---------------------------------------------------------
        void DrawWalker(Graphics g, DateTime now, float t)
        {
            bool moving = wState == Walk.Jalan || wState == Walk.Pulang;
            bool petting = now < petUntil;

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(sh, 52, 136, 124, 10);

            GraphicsState flip = g.Save();
            if (dir < 0) { g.TranslateTransform(WW, 0); g.ScaleTransform(-1, 1); }

            Face f = new Face();
            f.Headphones = music;
            f.Eyes = now < blinkEnd ? 1 : 0;
            f.LookX = wLookX * 2.5f;
            f.Look = wLookY * 2.5f;
            f.Big = chasing || wState == Walk.Naik || (!wPerched && !float.IsNaN(wy) && wy < FloorY - 2); // kaget waktu lompat/jatuh
            f.NightCap = IsMalam(Clock(now));
            f.Shades = JumatSore(now);
            f.PartyHat = IsUltah(now);
            f.Sleepy = IsLarut(Clock(now)) && !chasing;
            if (petting) f.Eyes = 2;

            float sway = (float)Math.Sin(t * 3) * 6f;
            Color far = Blend(pal.Body, pal.Outline, 0.25f);

            bool idleAct = wIdleAct && wState == Walk.Diam && !chasing;
            if (pal.Kind == 1 && wState == Walk.Diam && !chasing && !idleAct && t % 10f < 3f) Chew(f, t); // hamster ngemil pas berhenti
            if (pal.Kind == 2 && idleAct) sway = (float)Math.Sin(t * 8) * 12f; // fox mengibas ekor sambil mengendus
            if (pal.Kind == 0 && idleAct) { f.Eyes = 1; f.Tongue = true; }     // kucing jilat kaki
            if (pal.Kind == 2 && chasing && wState == Walk.Diam)
            {
                // fox menerkam kursor: jongkok -> lompat melengkung (hidung naik lalu menukik)
                float jp = (t % 1.6f) / 1.6f;
                if (jp < 0.5f)
                {
                    float a = jp / 0.5f;
                    g.TranslateTransform(110, 100);
                    g.RotateTransform(-12f * (float)Math.Cos(a * Math.PI));
                    g.TranslateTransform(-110, -100 - (float)Math.Sin(a * Math.PI) * 22f);
                }
                else g.TranslateTransform(0, (float)Math.Sin((jp - 0.5f) / 0.5f * Math.PI) * 3f); // jongkok siap-siap
            }

            if (wState == Walk.Tidur)
            {
                f.Eyes = petting ? 2 : 1;
                float br = (float)Math.Sin(t * 1.6) * 1.5f; // napas
                if (pal.Kind == 1)
                {
                    // hamster: meringkuk jadi bola, kepala nempel di depan
                    using (Pen ol = RoundPen(pal.Outline, 3f)) FillDrawEllipse(g, pal.Body, ol, 62, 84 - br, 104, 58 + br);
                    using (Pen s = RoundPen(pal.Stripe, 3f)) g.DrawArc(s, 74, 92 - br, 70, 40, 200, 110);
                    DrawSmallHead(g, f, 146, 110);
                    using (Pen ol = RoundPen(pal.Outline, 2.2f))
                    {
                        FillDrawEllipse(g, pal.Body, ol, 128, 128, 14, 9);
                        FillDrawEllipse(g, pal.Body, ol, 142, 129, 14, 9);
                    }
                }
                else
                {
                    if (pal.Kind == 0) DrawTail(g, P(66, 124), P(36, 134), P(64, 148), P(116, 144), 14);
                    using (Pen ol = RoundPen(pal.Outline, 3f))
                    {
                        FillDrawEllipse(g, pal.Body, ol, 58, 98 - br, 112, 42 + br);
                        FillDrawEllipse(g, pal.Body, ol, 140, 130, 20, 11);
                        FillDrawEllipse(g, pal.Body, ol, 156, 132, 20, 11);
                    }
                    DrawSmallHead(g, f, 160, 104);
                    // fox: ekor tebal melingkar ke depan, menutupi dagu
                    if (pal.Kind == 2) DrawTail(g, P(64, 122), P(40, 152), P(150, 158), P(184, 130), 14);
                }
                g.Restore(flip);
                DrawZzz(g, t, dir > 0 ? 176 : 14, 34);
                return;
            }

            if (pal.Kind == 1)
            {
                // hamster: badan bulat rendah, kaki pendek lari kecil-kecil cepat
                if (idleAct)
                {
                    // lari di DALAM roda: roda digambar dulu, hamster dikecilkan & ditaruh di dasar roda
                    DrawWheel(g, t);
                    g.TranslateTransform(110, 141); g.ScaleTransform(0.55f, 0.55f); g.TranslateTransform(-118, -140);
                }
                bool run = moving || idleAct;
                float hp = idleAct ? t * 13f : wPhase * 1.8f, ha = run ? 6f : 0f, PI = (float)Math.PI;
                DrawStub(g, 84, hp, ha, far);
                DrawStub(g, 138, hp + PI, ha, far);
                float hb = run ? (float)Math.Abs(Math.Sin(hp)) * 2f : 0f;
                using (Pen ol = RoundPen(pal.Outline, 3f)) FillDrawEllipse(g, pal.Body, ol, 54, 82 - hb, 124, 56);
                FillDrawEllipse(g, pal.Belly, null, 80, 116 - hb, 78, 19);
                DrawStub(g, 96, hp + PI, ha, pal.Body);
                DrawStub(g, 150, hp, ha, pal.Body);
                DrawSmallHead(g, f, 150, 90 - hb);
                g.Restore(flip);
                if (petting) DrawHearts(g, now, dir > 0 ? 120 : 40, 24);
                return;
            }

            // ekor
            PointF t0 = P(62, 96), t1 = P(38, 96), t2 = P(30, 60 + sway), t3 = P(44, 42 + sway);
            DrawTail(g, t0, t1, t2, t3, 14);

            float amp = moving ? 9f : 0f;
            // kaki belakang (jauh) & depan (jauh)
            DrawLeg(g, 80, wPhase, amp, far);
            DrawLeg(g, 134, wPhase + (float)Math.PI, amp, far);

            using (Pen ol = RoundPen(pal.Outline, 3f)) FillDrawEllipse(g, pal.Body, ol, 58, 78, 108, 48);
            FillDrawEllipse(g, pal.Belly, null, 82, 106, 66, 17);

            // kaki belakang (dekat) & depan (dekat)
            DrawLeg(g, 92, wPhase + (float)Math.PI, amp, pal.Body);
            bool lick = pal.Kind == 0 && idleAct;
            if (!lick) DrawLeg(g, 146, wPhase, amp, pal.Body);

            float bob = moving ? (float)Math.Abs(Math.Sin(wPhase)) * 2.5f : 0f;
            if (pal.Kind == 2 && idleAct) DrawSmallHead(g, f, 166, 104 + (float)Math.Sin(t * 10) * 1.5f); // mengendus tanah
            else DrawSmallHead(g, f, 148, 66 - bob);
            if (lick)
            {
                // kaki depan diangkat ke mulut, naik-turun seperti menjilat
                float ly = (float)Math.Sin(t * 8) * 2.5f;
                using (Pen a = RoundPen(pal.Outline, 15)) g.DrawLine(a, 146, 110, 154, 88 + ly);
                using (Pen b = RoundPen(pal.Body, 10.5f)) g.DrawLine(b, 146, 110, 154, 88 + ly);
                using (Pen ol = RoundPen(pal.Outline, 2.2f)) FillDrawEllipse(g, pal.Body, ol, 146, 82 + ly, 15, 11);
            }

            g.Restore(flip);
            if (petting) DrawHearts(g, now, dir > 0 ? 120 : 40, 24);
        }

        // ekor per spesies: kucing = tipis, fox = tebal + ujung putih, hamster = tidak kelihatan
        void DrawTail(Graphics g, PointF p0, PointF p1, PointF p2, PointF p3, float w)
        {
            if (pal.Kind == 1) return;
            float k = pal.Kind == 2 ? 1.7f : 1f;
            using (Pen a = RoundPen(pal.Outline, w * k)) g.DrawBezier(a, p0, p1, p2, p3);
            using (Pen b = RoundPen(pal.Body, (w - 5) * k)) g.DrawBezier(b, p0, p1, p2, p3);
            if (pal.Kind == 2)
            {
                float r = (w - 5) * k * 0.62f;
                FillDrawEllipse(g, pal.Belly, null, p3.X - r, p3.Y - r, r * 2, r * 2);
            }
        }

        // kaki hamster: cuma telapak kecil yang ngintip di bawah badan
        // roda hamster di belakang badan, jari-jarinya berputar
        void DrawWheel(Graphics g, float t)
        {
            const float cx = 110, cy = 76, r = 70;
            using (Pen st = RoundPen(Palette.C(0x8A8F99), 4f))
            {
                g.DrawLine(st, cx, cy, cx - 40, 148);
                g.DrawLine(st, cx, cy, cx + 40, 148);
            }
            using (Pen sp = RoundPen(Palette.C(0xC3C8D0), 2f))
                for (int i = 0; i < 8; i++)
                {
                    double a = t * 5 + i * Math.PI / 4;
                    g.DrawLine(sp, cx, cy, cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
                }
            using (Pen rim = RoundPen(Palette.C(0x6E7480), 5f)) g.DrawEllipse(rim, cx - r, cy - r, r * 2, r * 2);
            using (SolidBrush hub = new SolidBrush(Palette.C(0x6E7480))) g.FillEllipse(hub, cx - 5, cy - 5, 10, 10);
        }

        static void Chew(Face f, float t)
        {
            float s = (float)Math.Sin(t * 14);
            f.Puff = 9f + s * 2f; f.Munch = s; f.MouthO = false;
        }

        void DrawStub(Graphics g, float x, float phase, float amp, Color col)
        {
            float fx = x + (float)Math.Sin(phase) * amp;
            float fy = 132 - Math.Max(0, (float)Math.Cos(phase)) * (amp > 0 ? 3 : 0);
            using (Pen ol = RoundPen(pal.Outline, 2.2f)) FillDrawEllipse(g, col, ol, fx - 8, fy, 16, 9);
        }

        void DrawLeg(Graphics g, float hipX, float phase, float amp, Color col)
        {
            float s = (float)Math.Sin(phase), c = (float)Math.Cos(phase);
            float fx = hipX + s * amp;
            float fy = 136 - Math.Max(0, c) * (amp > 0 ? 5 : 0);
            using (Pen a = RoundPen(pal.Outline, 15)) g.DrawLine(a, hipX, 110, fx, fy);
            using (Pen b = RoundPen(col, 10.5f)) g.DrawLine(b, hipX, 110, fx, fy);
            using (Pen ol = RoundPen(pal.Outline, 2.2f)) FillDrawEllipse(g, col, ol, fx - 7, fy - 3, 17, 9);
        }

        void DrawSmallHead(Graphics g, Face f, float cx, float cy)
        {
            GraphicsState s = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(0.6f, 0.6f);
            g.TranslateTransform(-130, -78);
            DrawHead(g, 0, f);
            g.Restore(s);
        }

        // ---------------------------------------------------------
        //  MENU (klik kanan kucing / ikon di tray)
        // ---------------------------------------------------------
        ToolStripMenuItem miNow, miShow, miCounter, miMouse, miThrough, miStartup, miWalk;
        List<ToolStripMenuItem> themeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> kindItems = new List<ToolStripMenuItem>();
        ToolStripMenuItem title;
        static readonly string[] KindEmoji = { "\U0001F431", "\U0001F439", "\U0001F98A" };

        void SetTheme(int idx)
        {
            cfg.Theme = idx; pal = Palette.All[idx]; SyncMenu(); SaveCfg();
            Icon old = trayIcon; trayIcon = MakeIcon(); tray.Icon = trayIcon; old.Dispose();
        }
        List<ToolStripMenuItem> sizeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> modeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> hpItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> breakItems = new List<ToolStripMenuItem>();
        ToolStripMenuItem miGreet;

        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            title = new ToolStripMenuItem("Kucing Ketik");
            title.Enabled = false;
            menu.Items.Add(title);
            miNow = new ToolStripMenuItem("Sekarang: -");
            miNow.Enabled = false;
            menu.Items.Add(miNow);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mode = new ToolStripMenuItem("Aktivitas");
            ToolStripMenuItem auto = new ToolStripMenuItem("Otomatis (ikut aplikasi)", null, delegate { cfg.Mode = -1; SyncMenu(); SaveCfg(); });
            modeItems.Add(auto); mode.DropDownItems.Add(auto);
            mode.DropDownItems.Add(new ToolStripSeparator());
            for (int i = 0; i < ActName.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(ActName[i], null, delegate { cfg.Mode = idx; SyncMenu(); SaveCfg(); });
                modeItems.Add(it); mode.DropDownItems.Add(it);
            }
            mode.DropDownItems.Add(new ToolStripSeparator());
            mode.DropDownItems.Add(new ToolStripMenuItem("Edit daftar aplikasi...", null, delegate
            {
                SaveCfg();
                try { Process.Start("notepad.exe", "\"" + Settings.FilePath + "\""); } catch { }
            }));
            menu.Items.Add(mode);

            ToolStripMenuItem hp = new ToolStripMenuItem("Headphone");
            string[] hpNames = { "Otomatis (Spotify muter)", "Selalu pakai", "Lepas" };
            for (int i = 0; i < hpNames.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(hpNames[i], null, delegate { cfg.Headphone = idx; SyncMenu(); SaveCfg(); });
                hpItems.Add(it); hp.DropDownItems.Add(it);
            }
            menu.Items.Add(hp);

            ToolStripMenuItem brk = new ToolStripMenuItem("Pengingat istirahat");
            int[] brkMins = { 0, 30, 45, 60, 90 };
            for (int i = 0; i < brkMins.Length; i++)
            {
                int mins = brkMins[i];
                ToolStripMenuItem it = new ToolStripMenuItem(mins == 0 ? "Mati" : "Tiap " + Duration(TimeSpan.FromMinutes(mins)) + " ngetik", null, delegate
                {
                    cfg.BreakMin = mins; breakSnooze = DateTime.MinValue; SyncMenu(); SaveCfg();
                });
                it.Tag = mins;
                breakItems.Add(it); brk.DropDownItems.Add(it);
            }
            brk.DropDownItems.Add(new ToolStripSeparator());
            brk.DropDownItems.Add(new ToolStripMenuItem("Coba sekarang", null, delegate { BreakReminder(DateTime.Now); }));
            menu.Items.Add(brk);
            miGreet = new ToolStripMenuItem("Sapaan pagi / makan siang / malam", null, delegate { cfg.Greet = !cfg.Greet; SyncMenu(); SaveCfg(); });
            menu.Items.Add(miGreet);

            miWalk =new ToolStripMenuItem("Boleh jalan-jalan", null, delegate { cfg.Walk = !cfg.Walk; SyncMenu(); SaveCfg(); });
            menu.Items.Add(miWalk);
            menu.Items.Add(new ToolStripMenuItem("Jalan-jalan sekarang", null, delegate { if (!away && Visible) StartWalk(DateTime.Now); }));
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem kind = new ToolStripMenuItem("Jenis hewan");
            for (int k = 0; k < Palette.KindName.Length; k++)
            {
                int kk = k;
                ToolStripMenuItem it = new ToolStripMenuItem(Palette.KindName[k], null, delegate
                {
                    if (pal.Kind == kk) return;
                    for (int j = 0; j < Palette.All.Length; j++) if (Palette.All[j].Kind == kk) { SetTheme(j); break; }
                });
                kindItems.Add(it); kind.DropDownItems.Add(it);
            }
            menu.Items.Add(kind);

            ToolStripMenuItem theme = new ToolStripMenuItem("Warna");
            for (int i = 0; i < Palette.All.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(Palette.All[i].Name, null, delegate { SetTheme(idx); });
                themeItems.Add(it); theme.DropDownItems.Add(it);
            }
            menu.Items.Add(theme);

            ToolStripMenuItem size = new ToolStripMenuItem("Ukuran");
            for (int i = 0; i < SizeName.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(SizeName[i], null, delegate { cfg.Size = idx; ApplySize(true); SyncMenu(); SaveCfg(); });
                sizeItems.Add(it); size.DropDownItems.Add(it);
            }
            menu.Items.Add(size);

            miShow = new ToolStripMenuItem("Sembunyikan", null, delegate { ToggleVisible(); });
            miCounter = new ToolStripMenuItem("Tampilkan penghitung", null, delegate { cfg.Counter = !cfg.Counter; SyncMenu(); SaveCfg(); });
            miMouse = new ToolStripMenuItem("Ikut klik mouse", null, delegate { cfg.Mouse = !cfg.Mouse; SyncMenu(); SaveCfg(); });
            miThrough = new ToolStripMenuItem("Tembus klik (kucing tidak bisa digeser/diklik)", null, delegate
            {
                cfg.ClickThrough = !cfg.ClickThrough; SetClickThrough(cfg.ClickThrough); walker.SetClickThrough(cfg.ClickThrough);
                bubbleWin.SetClickThrough(cfg.ClickThrough); SyncMenu(); SaveCfg();
            });
            miStartup = new ToolStripMenuItem("Jalan saat Windows mulai", null, delegate { SetStartup(!GetStartup()); SyncMenu(); });
            menu.Items.Add(miShow);
            menu.Items.Add(miCounter);
            menu.Items.Add(miMouse);
            menu.Items.Add(miThrough);
            menu.Items.Add(miStartup);
            menu.Items.Add(new ToolStripMenuItem("Reset penghitung", null, delegate
            {
                string n = cfg.Total.ToString("N0", new CultureInfo("id-ID"));
                if (MessageBox.Show("Reset penghitung " + n + " ketukan ke 0?", "Kucing Ketik",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                { cfg.Total = 0; SaveCfg(); }
            }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Keluar", null, delegate { Close(); }));

            menu.Opening += delegate { SyncMenu(); };
            SyncMenu();
        }

        void SyncMenu()
        {
            for (int i = 0; i < themeItems.Count; i++)
            {
                themeItems[i].Checked = i == cfg.Theme;
                themeItems[i].Visible = Palette.All[i].Kind == pal.Kind; // warna cuma untuk hewan yang dipilih
            }
            for (int i = 0; i < kindItems.Count; i++) kindItems[i].Checked = i == pal.Kind;
            string nama = Palette.KindName[pal.Kind] + " Ketik"; // judul ikut hewan
            title.Text = KindEmoji[pal.Kind] + " " + nama;
            if (tray != null) tray.Text = nama;
            for (int i = 0; i < sizeItems.Count; i++) sizeItems[i].Checked = i == cfg.Size;
            for (int i = 0; i < modeItems.Count; i++) modeItems[i].Checked = (i - 1) == cfg.Mode;
            for (int i = 0; i < hpItems.Count; i++) hpItems[i].Checked = i == cfg.Headphone;
            foreach (ToolStripMenuItem it in breakItems) it.Checked = (int)it.Tag == cfg.BreakMin;
            miGreet.Checked = cfg.Greet;
            miNow.Text = "Sekarang: " + detected;
            miShow.Text = Visible ? "Sembunyikan" : "Tampilkan";
            miWalk.Checked = cfg.Walk;
            miCounter.Checked = cfg.Counter;
            miMouse.Checked = cfg.Mouse;
            miThrough.Checked = cfg.ClickThrough;
            miStartup.Checked = GetStartup();
        }

        void ToggleVisible()
        {
            if (Visible)
            {
                Hide();
                if (away) { away = false; walker.Hide(); }
                nextPeek = DateTime.Now.AddMinutes(PeekAfterMin); // lama disembunyikan -> nanti ngintip
            }
            else
            {
                if (peeking) { peeking = false; walker.Hide(); }
                nextPeek = DateTime.MaxValue;
                Show(); Tick();
            }
        }

        void ShowMenu()
        {
            Native.SetForegroundWindow(Handle);
            menu.Show(Cursor.Position);
        }

        void Pet() { petUntil = DateTime.Now.AddSeconds(1.6); }

        void OnHomeMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Point before = Location;
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // geser jendela
                if (Location == before) { if (!away) Pet(); }       // klik tanpa geser = elus kucing
                else { cfg.X = Left; cfg.Y = Top; SaveCfg(); }
            }
            else if (e.Button == MouseButtons.Right) ShowMenu();
        }

        void OnWalkerMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && peeking) { ToggleVisible(); return; } // klik yang ngintip -> muncul lagi
            if (e.Button == MouseButtons.Left) { Pet(); if (away) wState = Walk.Pulang; }
            else if (e.Button == MouseButtons.Right) ShowMenu();
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static bool GetStartup()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && k.GetValue("KucingKetik") != null;
        }

        static void SetStartup(bool on)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue("KucingKetik", "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue("KucingKetik", false);
            }
        }

        Icon MakeIcon()
        {
            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.ScaleTransform(32f / 134f, 32f / 134f);
                    g.TranslateTransform(-63, -2);
                    DrawHead(g, 0, new Face());
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }
    }

    // ---------------------------------------------------------
    //  Win32
    // ---------------------------------------------------------
    static class Native
    {
        public delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int idx, int val);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextLength(IntPtr hWnd);
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            bool fresh;
            using (Mutex m = new Mutex(true, "KucingKetik_SatuSaja", out fresh))
            {
                if (!fresh) return; // sudah jalan
                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new CatForm());
            }
        }
    }
}
