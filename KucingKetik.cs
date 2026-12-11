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
        public int Kind; // 0 = kucing, 1 = hamster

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
        };
        public static readonly string[] KindName = { "Kucing", "Hamster" };

        // disimpan di config sebagai "Hewan/Warna" (mis. Hamster/Golden) supaya tidak geser kalau daftar diubah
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
            "windowsterminal", "wt", "cmd", "powershell", "pwsh", "githubdesktop", "postman", "heidisql",
            "dbeaver", "laragon" };

        // ngobrol sama AI: aplikasi desktop & judul tab browser
        public static readonly string[] AI = { "claude", "chatgpt" };
        public static readonly string[] AITitles = { "chatgpt", "claude", "gemini", "copilot", "perplexity", "deepseek" };

        // terminal: kalau sedang menjalankan Claude Code -> mode AI (selain itu tetap Laptop)
        public static readonly string[] Terminals = {
            "windowsterminal", "wt", "cmd", "powershell", "pwsh", "conhost", "openconsole", "wezterm-gui", "alacritty", "mintty", "tabby", "hyper", "warp" };

        // Claude Code mengganti judul terminal jadi "<ikon> <nama sesi>": spinner saat bekerja, bintang saat menunggu kamu
        public const string CCSpin = "◐◓◑◒", CCIdle = "✳✻✽✶✢·";
        public static bool CCWorking(string t) { return t.Length > 0 && (CCSpin.IndexOf(t[0]) >= 0 || (t[0] >= '⠀' && t[0] <= '⣿')); }
        public static bool IsClaudeCodeTitle(string t)
        {
            return t.Contains("claude code") || CCWorking(t) || (t.Length > 1 && CCIdle.IndexOf(t[0]) >= 0 && t[1] == ' ');
        }

        public static readonly string[] Meeting = {
            "zoom", "cpthost", "teams", "ms-teams", "webex", "ciscocollabhost", "skype" };

        public static readonly string[] MeetingTitles = {
            "google meet", "zoom meeting", "microsoft teams" };

        public static readonly string[] Desain = {
            "figma", "photoshop", "illustrator", "clipstudiopaint", "krita", "blender", "coreldraw", "canva" };

        public static readonly string[] DesainTitles = {
            "figma", "canva", "excalidraw", "draw.io" };

        public static readonly string[] Baca = {
            "acrord32", "acrobat", "foxitpdfreader", "foxitreader", "sumatrapdf", "calibre", "ebook-viewer", "kindle" };

        public static readonly string[] Nonton = {
            "vlc", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "potplayer", "potplayer64", "potplayermini",
            "potplayermini64", "wmplayer", "mpv", "kmplayer", "netflix", "primevideo", "disneyplus", "video.ui", "stremio" };

        // kata di judul tab browser yang artinya lagi nonton
        public static readonly string[] VideoTitles = {
            "youtube", "netflix", "vidio", "nonton" };

        public static readonly string[] Game = {
            "robloxplayerbeta", "genshinimpact", "osu!", "play together", "skychildrenoflight" };

        // folder instalasi game -> otomatis dianggap game
        public static readonly string[] GamePaths = {
            "\\steamapps\\common\\", "\\epic games\\", "\\riot games\\", "\\xboxgames\\", "\\gog galaxy\\games\\",
            "\\ubisoft game launcher\\games\\", "\\hoyoplay\\games\\", "\\games\\" };

        public static readonly string[] Musik = {
            "spotify", "ytmdesktop", "youtube music" };

        // jendela yang tidak dianggap "game" walau layar penuh
        public static readonly string[] NotGame = {
            "explorer", "searchhost", "startmenuexperiencehost", "shellexperiencehost", "lockapp",
            "applicationframehost", "textinputhost", "kucingketik", "powerpnt", "vlc", "mpv" };

        // situs musik di browser
        public static readonly string[] MusicSites = {
            "youtube music", "spotify" };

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

    enum Act { Ngetik = 0, Laptop = 1, Nonton = 2, Game = 3, Meeting = 4, Desain = 5, Baca = 6, AI = 7 }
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
        public int ObsMode = 0;     // 0 mati, 1 hijau, 2 biru, 3 magenta
        public int ObsX = int.MinValue, ObsY = int.MinValue;
        public bool Counter = true, Mouse = true, ClickThrough = false, Walk = true;
        public long Total = 0;
        public string AppLaptop = "", AppNonton = "", AppGame = "", AppMusik = "";
        public string AppMeeting = "", AppDesain = "", AppBaca = "", AppAI = "";
        public int BreakMin = 60;   // pengingat istirahat (menit), 0 = mati
        public bool Greet = true;   // sapaan pagi / makan siang / malam
        public string LastPagi = "", LastSiang = "";
        public string Ultah = "14-12", LastUltah = ""; // tanggal ulang tahun (tgl-bln) -> topi pesta, kue & ucapan
        public string ChatKey = "Ctrl+Alt+C"; // tombol pintas kotak chat stream (kosong = mati)
        public string EmoteKey = "Ctrl+Alt";  // emote cepat: EmoteKey + 1..5 (kosong = mati)
        public string PapanMulai = "Bentar lagi mulai~", PapanEnding = "Makasih udah nonton!"; // tulisan papan scene
        public string BrbKet = "Sholat dulu~"; public int BrbMin = 5; // keterangan & lama BRB (diatur lewat menu Papan scene > BRB...)
        public string LiveMulai = ""; // waktu mulai timer live (diisi otomatis, supaya timer tetap jalan walau aplikasi dibuka ulang)
        public bool Lagu = true; // tampilkan judul lagu Spotify yang sedang diputar di depan meja
        public int Kaget = 2;   // kaget sama suara keras tiba-tiba: 0 mati, 1 peka, 2 normal, 3 jarang
        public bool AksSemanggi = true; // aksesori khas: semanggi di telinga
        public bool Momen = true;   // kostum & ucapan hari besar (Tahun Baru, Ramadan, Lebaran, 17 Agustus, Natal)
        public bool Baterai = true; // reaksi baterai laptop (lemas kalau lemah, semangat kalau dicas)
        public string Lebaran = ""; // tanggal Lebaran manual (yyyy-MM-dd, boleh beberapa dipisah koma); kosong = dihitung otomatis
        public string Buka = "18:00"; // jam buka puasa (maghrib) untuk animasi Ramadan
        public string LastMomen = ""; // ucapan hari besar yang sudah muncul hari ini (tanggal:kunci,kunci)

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
                        case "ObsMode": int.TryParse(v, out s.ObsMode); break;
                        case "ObsX": int.TryParse(v, out s.ObsX); break;
                        case "ObsY": int.TryParse(v, out s.ObsY); break;
                        case "Counter": s.Counter = v == "1"; break;
                        case "Mouse": s.Mouse = v == "1"; break;
                        case "ClickThrough": s.ClickThrough = v == "1"; break;
                        case "Walk": s.Walk = v == "1"; break;
                        case "Total": complete = long.TryParse(v, out s.Total); break;
                        case "AppLaptop": s.AppLaptop = v; break;
                        case "AppNonton": s.AppNonton = v; break;
                        case "AppGame": s.AppGame = v; break;
                        case "AppMusik": s.AppMusik = v; break;
                        case "AppMeeting": s.AppMeeting = v; break;
                        case "AppDesain": s.AppDesain = v; break;
                        case "AppBaca": s.AppBaca = v; break;
                        case "AppAI": s.AppAI = v; break;
                        case "BreakMin": int.TryParse(v, out s.BreakMin); break;
                        case "Greet": s.Greet = v == "1"; break;
                        case "LastPagi": s.LastPagi = v; break;
                        case "LastSiang": s.LastSiang = v; break;
                        case "Ultah": s.Ultah = v; break;
                        case "LastUltah": s.LastUltah = v; break;
                        case "ChatKey": s.ChatKey = v; break;
                        case "EmoteKey": s.EmoteKey = v; break;
                        case "PapanMulai": s.PapanMulai = v; break;
                        case "BrbKet": s.BrbKet = v; break;
                        case "BrbMin": int.TryParse(v, out s.BrbMin); break;
                        case "LiveMulai": s.LiveMulai = v; break;
                        case "Lagu": s.Lagu = v == "1"; break;
                        case "Kaget": int.TryParse(v, out s.Kaget); break;
                        case "AksSemanggi": s.AksSemanggi = v == "1"; break;
                        case "PapanEnding": s.PapanEnding = v; break;
                        case "Momen": s.Momen = v == "1"; break;
                        case "Baterai": s.Baterai = v == "1"; break;
                        case "Lebaran": s.Lebaran = v; break;
                        case "Buka": s.Buka = v; break;
                        case "LastMomen": s.LastMomen = v; break;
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
            if (s.Mode < -1 || s.Mode > 6) s.Mode = -1;
            if (s.Headphone < 0 || s.Headphone > 2) s.Headphone = 0;
            if (s.ObsMode < 0 || s.ObsMode > 3) s.ObsMode = 0;
            if (s.BreakMin < 0 || s.BreakMin > 600) s.BreakMin = 60;
            if (s.Kaget < 0 || s.Kaget > 3) s.Kaget = 2;
            if (s.BrbMin < 0 || s.BrbMin > 180) s.BrbMin = 5;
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
                    "AppMeeting=" + AppMeeting, "AppDesain=" + AppDesain, "AppBaca=" + AppBaca, "AppAI=" + AppAI,
                    "",
                    "X=" + X, "Y=" + Y, "Size=" + Size, "Theme=" + Palette.All[Theme].Key, "Mode=" + Mode, "Headphone=" + Headphone,
                    "ObsMode=" + ObsMode, "ObsX=" + ObsX, "ObsY=" + ObsY,
                    "Counter=" + B(Counter), "Mouse=" + B(Mouse), "ClickThrough=" + B(ClickThrough), "Walk=" + B(Walk),
                    "BreakMin=" + BreakMin, "Greet=" + B(Greet), "LastPagi=" + LastPagi, "LastSiang=" + LastSiang, "Ultah=" + Ultah, "LastUltah=" + LastUltah,
                    "ChatKey=" + ChatKey,
                    "# Emote cepat: EmoteKey + 1 tepuk tangan, 2 kaget, 3 ketawa, 4 sedih, 5 GG  (kosong = mati)",
                    "EmoteKey=" + EmoteKey,
                    "# Papan scene: EmoteKey + 6 starting soon, + 7 BRB, + 8 ending, + 0 tutup. Tulisan papan bisa diganti:",
                    "PapanMulai=" + PapanMulai, "BrbKet=" + BrbKet, "BrbMin=" + BrbMin, "LiveMulai=" + LiveMulai, "Lagu=" + B(Lagu), "Kaget=" + Kaget, "AksSemanggi=" + B(AksSemanggi), "PapanEnding=" + PapanEnding,
                    "",
                    "# Momen (hari besar)",
                    "# Lebaran: kosong = dihitung otomatis (kalender Umm al-Qura, bisa beda 1 hari dengan sidang isbat).",
                    "#   Isi manual kalau perlu, mis. Lebaran=2027-03-10  |  Buka = jam buka puasa (maghrib), mis. Buka=18:05",
                    "Momen=" + B(Momen), "Baterai=" + B(Baterai), "Lebaran=" + Lebaran, "Buka=" + Buka, "LastMomen=" + LastMomen,
                    "",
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
        public bool CallMic;        // headset call + mikrofon (mode Meeting)
        public bool Beret;          // topi baret seniman (mode Desain)
        public bool ReadingGlasses; // kacamata baca (mode Baca)
        public bool SantaHat;       // topi santa (Natal)
        public bool Peci;           // peci hitam (Lebaran)
        public bool Headband;       // ikat kepala merah putih (17 Agustus)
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

        // kanvas = bitmap Windows (DIB) yang langsung digambari GDI+: tidak perlu disalin ke HBITMAP baru tiap frame,
        // dan PArgb (alpha premultiplied) adalah format tercepat GDI+ sekaligus format yang diminta UpdateLayeredWindow
        static readonly Dictionary<Bitmap, IntPtr[]> dibs = new Dictionary<Bitmap, IntPtr[]>(); // bmp -> { memDc, hBmp, objek lama }

        public static Bitmap NewCanvas(int w, int h)
        {
            Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 }; // tinggi negatif = baris dari atas
            IntPtr bits;
            IntPtr hBmp = Native.CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (hBmp == IntPtr.Zero || bits == IntPtr.Zero) return new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); // cadangan: cara lama
            IntPtr memDc = Native.CreateCompatibleDC(IntPtr.Zero);
            IntPtr old = Native.SelectObject(memDc, hBmp);
            Bitmap bmp = new Bitmap(w, h, w * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, bits);
            dibs[bmp] = new[] { memDc, hBmp, old };
            return bmp;
        }

        public static void FreeCanvas(Bitmap bmp)
        {
            if (bmp == null) return;
            IntPtr[] d;
            bool dib = dibs.TryGetValue(bmp, out d);
            bmp.Dispose(); // lepas GDI+ dulu, baru memorinya
            if (!dib) return;
            dibs.Remove(bmp);
            Native.SelectObject(d[0], d[2]);
            Native.DeleteObject(d[1]);
            Native.DeleteDC(d[0]);
        }

        public void Present(Bitmap bmp, int x, int y) { Present(bmp, x, y, 255); }

        public void Present(Bitmap bmp, int x, int y, byte alpha)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr[] d;
            bool dib = dibs.TryGetValue(bmp, out d); // kanvas DIB: langsung dipakai, tanpa salin
            IntPtr memDc = dib ? d[0] : Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = dib ? IntPtr.Zero : bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = dib ? IntPtr.Zero : Native.SelectObject(memDc, hBmp);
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
                if (!dib)
                {
                    Native.SelectObject(memDc, old);
                    Native.DeleteObject(hBmp);
                    Native.DeleteDC(memDc);
                }
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    // ---------------------------------------------------------
    //  Kotak ketik chat untuk stream: yang kamu ketik di sini muncul di balon kucing
    // ---------------------------------------------------------
    class ChatBox : Form
    {
        public const int MaxLen = 120;
        public readonly TextBox Input = new TextBox();
        public Action<string> Send;
        string last = "";
        IntPtr prev = IntPtr.Zero;
        bool done = true;

        public ChatBox(float d)
        {
            Text = "Kucing Ketik - Chat";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(0x3A, 0x3A, 0x3A);

            Panel box = new Panel();
            box.BackColor = Color.White;
            Input.BorderStyle = BorderStyle.None;
            Input.BackColor = Color.White;
            Input.ForeColor = Color.FromArgb(0x2B, 0x2B, 0x2B);
            Input.Font = new Font("Segoe UI", 12f);
            Input.MaxLength = MaxLen;
            Label hint = new Label();
            hint.AutoSize = false;
            hint.ForeColor = Color.FromArgb(0xC8, 0xC8, 0xC8);
            hint.Font = new Font("Segoe UI", 8.5f);
            hint.Text = "Enter = kirim ke balon   ·   Esc = batal   ·   ↑ = pesan terakhir";

            int pad = (int)(10 * d), w = (int)(380 * d), ih = Input.PreferredHeight;
            box.SetBounds(pad, pad, w - pad * 2, ih + (int)(12 * d));
            Input.SetBounds((int)(8 * d), (int)(6 * d), box.Width - (int)(16 * d), ih);
            box.Controls.Add(Input);
            hint.SetBounds(pad, box.Bottom + (int)(5 * d), box.Width, (int)(18 * d));
            Controls.Add(box);
            Controls.Add(hint);
            ClientSize = new Size(w, hint.Bottom + (int)(6 * d));

            Input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Finish(true, true); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Finish(false, true); }
                else if (e.KeyCode == Keys.Up && Input.TextLength == 0 && last.Length > 0)
                {
                    e.SuppressKeyPress = true; Input.Text = last; Input.SelectionStart = Input.TextLength;
                }
            };
            Deactivate += delegate { Finish(false, false); }; // klik ke aplikasi lain = batal
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; } // WS_EX_TOOLWINDOW: tidak muncul di Alt+Tab
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // WDA_EXCLUDEFROMCAPTURE (Windows 10 2004+): kotak ini tidak ikut terekam OBS / screen share,
            // jadi penonton cuma lihat balon kucingnya
            try { Native.SetWindowDisplayAffinity(Handle, 0x11); } catch { }
            try { int round = 2; Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch { } // sudut bulat (Windows 11)
        }

        public void Open(Point at)
        {
            IntPtr fg = Native.GetForegroundWindow();
            prev = fg == Handle ? IntPtr.Zero : fg;
            done = false;
            Input.Text = "";
            Location = at;
            Show();
            Native.SetForegroundWindow(Handle);
            Activate();
            Input.Focus();
        }

        // restore = balikin fokus ke aplikasi sebelumnya (game, dll.)
        void Finish(bool send, bool restore)
        {
            if (done) return;
            done = true;
            string text = Input.Text.Trim();
            Input.Text = "";
            if (restore && prev != IntPtr.Zero && Native.IsWindow(prev)) Native.SetForegroundWindow(prev);
            Hide();
            if (send && text.Length > 0) { last = text; if (Send != null) Send(text); }
        }
    }

    // ---------------------------------------------------------
    //  Jendela "BRB": keterangan + lama waktu, ada tombol cepat
    // ---------------------------------------------------------
    class BrbDialog : Form
    {
        public Action<string, int> Started;
        readonly TextBox ket = new TextBox();
        readonly NumericUpDown min = new NumericUpDown();

        public BrbDialog(string current, int minutes)
        {
            Text = "BRB";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(380, 212);

            Label l1 = new Label(); l1.Text = "Keterangan:"; l1.SetBounds(12, 12, 356, 20);
            ket.SetBounds(12, 34, 356, 26); ket.MaxLength = 40; ket.Text = current;
            string[][] presets = { new[] { "Sholat", "Sholat dulu~" }, new[] { "Makan", "Makan dulu~" }, new[] { "Toilet", "Ke toilet bentar~" }, new[] { "Minum", "Ambil minum dulu~" } };
            List<Control> ctl = new List<Control> { l1, ket };
            for (int i = 0; i < presets.Length; i++) // tombol cepat, 4 sejajar
            {
                string val = presets[i][1];
                Button b = new Button(); b.Text = presets[i][0];
                b.SetBounds(12 + i * 90, 68, 86, 28);
                b.Click += delegate { ket.Text = val; ket.Focus(); ket.SelectAll(); };
                ctl.Add(b);
            }
            Label l2 = new Label(); l2.Text = "Waktu (menit):"; l2.AutoSize = true; l2.Location = new Point(12, 114);
            min.SetBounds(130, 111, 66, 26); min.Minimum = 0; min.Maximum = 180; min.Value = Math.Max(0, Math.Min(180, minutes));
            Label l3 = new Label(); l3.Text = "0 = tanpa timer"; l3.ForeColor = Color.Gray; l3.SetBounds(204, 114, 164, 22);
            Button cancel = new Button(); cancel.Text = "Batal"; cancel.SetBounds(160, 168, 92, 30);
            Button go = new Button(); go.Text = "Mulai BRB"; go.SetBounds(260, 168, 108, 30);
            ctl.AddRange(new Control[] { l2, min, l3, cancel, go });
            Controls.AddRange(ctl.ToArray());
            AcceptButton = go; CancelButton = cancel;
            cancel.Click += delegate { Close(); };
            go.Click += delegate
            {
                string k = ket.Text.Trim();
                if (k.Length == 0) k = "Bentar ya~";
                if (Started != null) Started(k, (int)min.Value);
                Close();
            };
            Shown += delegate { ket.Focus(); ket.SelectAll(); };
        }
    }

    // ---------------------------------------------------------
    //  Jendela green screen untuk OBS / streaming (Window Capture)
    // ---------------------------------------------------------
    class ObsWindow : Form
    {
        public Action<Graphics> Render;
        public Color Chroma = Color.FromArgb(0, 255, 0);

        public ObsWindow()
        {
            Text = "Kucing Ketik - OBS";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Chroma);
            if (Render != null) Render(e.Graphics);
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
        static readonly string[] ActName = { "Ngetik", "Main laptop", "Nonton", "Main game", "Meeting / Call", "Desain", "Baca", "Ngobrol sama AI" };
        static readonly string[] ObsName = { "Mati", "Hijau (#00FF00)", "Biru (#0000FF)", "Magenta (#FF00FF)" };
        static readonly Color[] ObsColors = { Color.Empty, Color.FromArgb(0, 255, 0), Color.FromArgb(0, 0, 255), Color.FromArgb(255, 0, 255) };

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
        ObsWindow obsWin;
        bool obsClosing = false;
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
        DateTime lastInput = DateTime.Now, lastKey = DateTime.MinValue, lastScroll = DateTime.MinValue;
        DateTime scrollAnimUntil = DateTime.MinValue;
        DateTime lastBack = DateTime.MinValue, lastBurstKey = DateTime.MinValue;
        DateTime frustratedUntil = DateTime.MinValue, proudUntil = DateTime.MinValue, copyPeekUntil = DateTime.MinValue;
        DateTime hlUntil = DateTime.MinValue, lastTick = DateTime.Now;
        DateTime nextBlink = DateTime.Now.AddSeconds(3), blinkEnd = DateTime.MinValue;
        DateTime petUntil = DateTime.MinValue, landUntil = DateTime.MinValue;
        DateTime startTime = DateTime.Now;
        int hlKey = -1, hlBtn = -1, hlPad = -1, scrollDir = 0, backStreak = 0, burstKeys = 0, modeOverride = -1, frame = 0;
        float leftT = 0f, rightT = 0f;

        // aktivitas
        Act autoAct = Act.Ngetik, act = Act.Ngetik;
        // kursor
        const double SwipeDur = 0.38;           // lama sekali cakar (detik)
        Point lastMouse;
        DateTime mouseMoved = DateTime.MinValue;
        float lookX = 0, lookY = 0, wLookX = 0, wLookY = 0;
        bool hunting = false, wasNear = false, swipeRight = false, chasing = false;
        bool wIdleAct = false; // aksi santai saat berhenti: hamster lari di roda, kucing jilat kaki

        // duduk di atas jendela aktif
        float wy = float.NaN, wvy = 0;        // posisi atas jendela kucing jalan (layar) & kecepatan jatuh
        bool wPerched = false, wPerchPending = false, testPerch = false;
        IntPtr perchHwnd = IntPtr.Zero;
        Rectangle perchRect;
        DateTime jumpStart; float jumpFromY;
        float FloorY { get { return Bottom - walker.Height; } }
        float FootY { get { return 144 * scale; } }   // telapak kaki di kanvas jalan


        // sambutan heboh kalau kamu balik setelah lama tidak aktif
        const double WelcomeAfterMin = 5, WelcomeDur = 4.0;
        DateTime welcomeStart = DateTime.MinValue;
        bool welcomePending = false;
        static float cheer, cheerT;   // 0..1 tangan melambai (dipakai StretchPaws)
        static float clapK;           // 0..1 tepuk tangan (emote)
        static bool testJumat = false; // --tes-jumat: paksa kacamata hitam

        static bool testUltah = false; // --tes-ultah
        bool IsUltah(DateTime now) { return testUltah || now.ToString("dd-MM") == cfg.Ultah.Trim().Replace('/', '-'); }

        bool JumatSore(DateTime now) { return testJumat || (now.DayOfWeek == DayOfWeek.Friday && Clock(now) >= 15 * 60); }
        DateTime alertUntil = DateTime.MinValue, nextSwipe = DateTime.MinValue, swipeStart = DateTime.MinValue, caughtUntil = DateTime.MinValue;
        PointF swipeTarget, caughtAt;

        bool fgMusic = false, spotifyOn = false, browserMusic = false, music = false;
        string songTitle = "", testSong = null; // lagu Spotify yang sedang diputar
        DateTime songNew = DateTime.MinValue;
        bool SongShown { get { return cfg.Lagu && songTitle.Length > 0; } }
        bool songScroll = false; // judul lagu kepanjangan -> berjalan (butuh 30 fps biar halus)
        DateTime lastSound = DateTime.MinValue;
        string detected = "-";
        Dictionary<uint, string[]> procCache = new Dictionary<uint, string[]>();
        HashSet<string> exLaptop, exNonton, exGame, exMusik, exMeeting, exDesain, exBaca, exAI;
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

            obsWin = new ObsWindow();
            obsWin.Icon = trayIcon;
            obsWin.ClientSize = ObsSize();
            obsWin.Render = DrawObs;
            obsWin.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) ShowMenu();
                else if (e.Button == MouseButtons.Left) Pet();
            };
            obsWin.Move += delegate
            {
                if (obsWin.Visible && obsWin.WindowState == FormWindowState.Normal) { cfg.ObsX = obsWin.Left; cfg.ObsY = obsWin.Top; }
            };
            obsWin.FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (!obsClosing) { e.Cancel = true; SetObsMode(0); }
            };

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
            RegisterChatKey();
            RegisterEmoteKeys();
            RestoreLive();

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
            string[] args = Environment.GetCommandLineArgs();
            int snap = Array.IndexOf(args, "--snap");
            if (Array.IndexOf(args, "--obs") > 0 && cfg.ObsMode == 0) cfg.ObsMode = 1;
            if (snap < 0 && cfg.ObsMode > 0) SetObsMode(cfg.ObsMode);
            SafeTick();
            if (Array.IndexOf(args, "--jalan") > 0) StartWalk(DateTime.Now);
            if (Array.IndexOf(args, "--tes-istirahat") > 0) BreakReminder(DateTime.Now);
            if (Array.IndexOf(args, "--tes-pagi") > 0) { string keep = cfg.LastPagi; GreetPagi(DateTime.Now); cfg.LastPagi = keep; SaveCfg(); }
            if (Array.IndexOf(args, "--tes-siang") > 0) { string keep = cfg.LastSiang; GreetSiang(DateTime.Now); cfg.LastSiang = keep; SaveCfg(); }
            if (Array.IndexOf(args, "--tes-malam") > 0) GreetMalam(DateTime.Now);
            if (Array.IndexOf(args, "--tes-jumat") > 0) testJumat = true;
            if (Array.IndexOf(args, "--tes-jendela") > 0) { testPerch = true; StartWalk(DateTime.Now); }
            if (Array.IndexOf(args, "--tes-ultah") > 0) { testUltah = true; cfg.LastUltah = ""; }
            if (Array.IndexOf(args, "--tes-sambut") > 0) welcomePending = true;
            if (Array.IndexOf(args, "--tes-meeting") > 0) modeOverride = (int)Act.Meeting;
            if (Array.IndexOf(args, "--tes-desain") > 0) modeOverride = (int)Act.Desain;
            if (Array.IndexOf(args, "--tes-baca") > 0) modeOverride = (int)Act.Baca;
            if (Array.IndexOf(args, "--tes-ai") > 0) modeOverride = (int)Act.AI;
            if (Array.IndexOf(args, "--tes-kesal") > 0) frustratedUntil = DateTime.Now.AddSeconds(4);
            if (Array.IndexOf(args, "--tes-puas") > 0) proudUntil = DateTime.Now.AddSeconds(4);
            if (Array.IndexOf(args, "--tes-kaget") > 0) Startle();
            if (Array.IndexOf(args, "--tes-atraksi") > 0) { trickTest = true; trick = 1; trickStart = DateTime.Now; }
            foreach (string a in args) // --tes-emote=1..5
            {
                int ek;
                if (a.StartsWith("--tes-emote=") && int.TryParse(a.Substring(12), out ek) && ek >= 1 && ek <= 5) Emote(ek);
                if (a.StartsWith("--tes-papan=") && int.TryParse(a.Substring(12), out ek) && ek >= 1 && ek <= 3) SetScene(ek, ek == 3 ? 0 : 1); // timer 1 menit
            }
            if (Array.IndexOf(args, "--tes-live") > 0) { liveStart = DateTime.Now.AddSeconds(-3590); liveHours = 0; } // pengingat jam pertama muncul 10 detik lagi (tidak disimpan)
            if (Array.IndexOf(args, "--tes-lagu") > 0) testSong = "Kucing Oren - Lagu Ngetik Sambil Ngopi di Pagi Hari"; // pura-pura Spotify lagi muter
            if (Array.IndexOf(args, "--tes-chat") > 0) SayChat("Halo chat! Hari ini kita ngoding bareng ya~");
            foreach (string mo in new[] { "tahunbaru", "sahur", "ngabuburit", "buka", "lebaran", "17an", "natal" })
                if (Array.IndexOf(args, "--tes-" + mo) > 0) { testMomen = mo; cfg.LastMomen = ""; }
            if (Array.IndexOf(args, "--tes-baterai") > 0) { testBat = 1; testBatUntil = DateTime.Now.AddSeconds(10); }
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
                // aksi santai saat berhenti (roda / jilat kaki)
                wState = Walk.Diam; dir = 1; wIdleAct = true;
                using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1f);
                wcanvas.Save(Path.Combine(folder, nm + "_santai.png"));
                wIdleAct = false;
                bool m = music; music = true; // pose di meja + headphone
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
                canvas.Save(Path.Combine(folder, nm + "_meja.png"));
                music = m;
            }
            // animasi khas: hamster ngunyah (t=1.1)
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

            Act keepAct = act;
            act = Act.Meeting;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "mode_meeting.png"));
            act = Act.Desain;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "mode_desain.png"));
            act = Act.Baca; scrollAnimUntil = now.AddSeconds(0.2);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "mode_baca.png"));
            scrollAnimUntil = DateTime.MinValue;
            // mode AI: dengar, mikir, menjawab (+ bohlam), tos
            act = Act.AI; ccActive = false; // jangan ikut terminal yang sedang aktif
            float[] aiT = { 1f, 1f, 5.5f, 0.75f };
            for (int i = 0; i < 4; i++)
            {
                lastKey = i == 0 ? now : now.AddSeconds(-60);
                aiSent = i == 1 ? now.AddSeconds(-1) : i == 2 ? now.AddSeconds(-5) : now.AddSeconds(-60);
                using (Graphics g = Begin(canvas)) DrawHome(g, now, aiT[i], false);
                canvas.Save(Path.Combine(folder, "mode_ai_" + new[] { "dengar", "mikir", "jawab", "tos" }[i] + ".png"));
            }
            lastKey = DateTime.MinValue; aiSent = DateTime.MinValue;
            act = Act.Laptop;
            frustratedUntil = now.AddSeconds(1);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_kesal.png"));
            frustratedUntil = DateTime.MinValue;
            proudUntil = now.AddSeconds(1);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "efek_puas.png"));
            proudUntil = DateTime.MinValue;
            act = keepAct;

            // aksesori khas
            { Palette kp = pal; Act ka = act; bool km = music; music = false;
              foreach (int kd in new[] { 1, 0 })
                  foreach (Act aa in new[] { Act.Ngetik, Act.Laptop })
                  {
                      pal = Array.Find(Palette.All, p => p.Kind == kd); act = aa;
                      using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
                      canvas.Save(Path.Combine(folder, "aksesori_" + Palette.KindName[kd] + "_" + aa + ".png"));
                  }
              pal = kp; act = ka; music = km; }
            // emote cepat (pose di tengah animasi)
            Act keepAct3 = act; act = Act.Ngetik;
            for (int k = 1; k <= 5; k++)
            {
                emoteKind = k; emoteStart = now.AddSeconds(-EmoteDur * 0.45);
                if (k == 5) welcomeStart = now.AddSeconds(-1.2);
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 2.1f, false);
                canvas.Save(Path.Combine(folder, "emote_" + k + ".png"));
            }
            welcomeStart = DateTime.MinValue; emoteKind = 6; emoteStart = now.AddSeconds(-EmoteDur * 0.12); startleWord = "KAGET!";
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 2.1f, false);
            canvas.Save(Path.Combine(folder, "emote_6_kaget_suara.png"));
            emoteKind = 0; emoteStart = DateTime.MinValue;
            float[] trT = { 2.1f, 2.1f, 0.6f, 2.1f, 1.6f };
            double[] trAt = { 2.0, 3.0, 2.0, 3.0, 2.0 };
            for (int k = 1; k <= 5; k++)
            {
                trick = k; trickStart = now.AddSeconds(-trAt[k - 1]);
                using (Graphics g = Begin(canvas)) DrawHome(g, now, trT[k - 1], false);
                canvas.Save(Path.Combine(folder, "atraksi_" + k + "_" + TrickName[k].Replace(' ', '_') + ".png"));
            }
            trick = 1; trickStart = now.AddSeconds(-5.2);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 2.1f, false);
            canvas.Save(Path.Combine(folder, "atraksi_1_nyangkut.png"));
            trick = 0;
            emoteKind = 0; emoteStart = DateTime.MinValue; welcomeStart = DateTime.MinValue;
            // papan scene
            for (int s = 1; s <= 3; s++)
            {
                scene = s; sceneEnd = s == 3 ? DateTime.MinValue : now.AddSeconds(4 * 60 + 37);
                welcomeStart = DateTime.MinValue;
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
                canvas.Save(Path.Combine(folder, "papan_" + s + ".png"));
            }
            string keepKet = cfg.BrbKet;
            cfg.BrbKet = "Makan dulu~"; scene = 2; sceneEnd = now.AddSeconds(5 * 60);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "papan_2_makan.png"));
            cfg.BrbKet = "Sholat dulu~";
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "papan_2_sholat.png"));
            cfg.BrbKet = keepKet;
            using (BrbDialog d = new BrbDialog("Sholat dulu~", 5))
            {
                d.Show(); Application.DoEvents();
                using (Bitmap bm = new Bitmap(d.Width, d.Height)) { d.DrawToBitmap(bm, new Rectangle(0, 0, d.Width, d.Height)); bm.Save(Path.Combine(folder, "dialog_brb.png")); }
                d.Close();
            }
            scene = 1; sceneEnd = now.AddSeconds(-1); welcomeStart = now.AddSeconds(-1);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "papan_1_mulai.png"));
            // timer live
            scene = 0; sceneEnd = DateTime.MinValue; welcomeStart = DateTime.MinValue;
            liveStart = now.AddSeconds(-(3600 + 23 * 60 + 45));
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "live_badge.png"));
            liveStart = DateTime.MinValue; liveLast = "01:23:45"; scene = 3; welcomeStart = DateTime.MinValue;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 4.5f, false);
            canvas.Save(Path.Combine(folder, "live_ending.png"));
            liveLast = "";
            scene = 0; sceneEnd = DateTime.MinValue; welcomeStart = DateTime.MinValue; act = keepAct3;
            // label lagu Spotify (sendiri & bareng timer live)
            songTitle = "Kucing Oren - Lagu Ngetik Sambil Ngopi di Pagi Hari"; songNew = DateTime.MinValue;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "lagu.png"));
            songTitle = "Hujan - Pagi"; liveStart = now.AddSeconds(-(2 * 3600 + 5 * 60));
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "lagu_live.png"));
            songTitle = "Kucing Oren - Lagu Ngetik Sambil Ngopi di Pagi Hari";
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1.7f, false);
            canvas.Save(Path.Combine(folder, "lagu_live_panjang.png"));
            songTitle = ""; liveStart = DateTime.MinValue;

            // momen & baterai
            foreach (string mo in new[] { "tahunbaru", "sahur", "ngabuburit", "buka", "lebaran", "17an", "natal" })
            {
                testMomen = mo;
                using (Graphics g = Begin(canvas)) DrawHome(g, now, 3.5f, false);
                canvas.Save(Path.Combine(folder, "momen_" + mo + ".png"));
            }
            testMomen = "lebaran"; wState = Walk.Diam; dir = 1;
            using (Graphics g = Begin(wcanvas)) DrawWalker(g, now, 1f);
            wcanvas.Save(Path.Combine(folder, "momen_lebaran_jalan.png"));
            testMomen = null;
            batLow = true;
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "baterai_lemah.png"));
            batLow = false; plugUntil = now.AddSeconds(0.9);
            using (Graphics g = Begin(canvas)) DrawHome(g, now, 1f, false);
            canvas.Save(Path.Combine(folder, "baterai_dicas.png"));
            plugUntil = DateTime.MinValue;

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
            Native.UnregisterHotKey(Handle, ChatHotkeyId);
            for (int i = 0; i < EmoteKeys.Length; i++) Native.UnregisterHotKey(Handle, EmoteHotkeyBase + i);
            if (chatBox != null) chatBox.Close();
            cfg.X = Left; cfg.Y = Top;
            obsClosing = true;
            if (obsWin != null)
            {
                if (obsWin.Visible && obsWin.WindowState == FormWindowState.Normal) { cfg.ObsX = obsWin.Left; cfg.ObsY = obsWin.Top; }
                obsWin.Close();
            }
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
            LayeredWindow.FreeCanvas(canvas);
            canvas = LayeredWindow.NewCanvas(w, h);
            Size = new Size(w, h);
            if (keepBottomRight) Location = new Point(oldR - w, oldB - h);
            if (obsWin != null) obsWin.ClientSize = ObsSize();

            int ww = (int)Math.Ceiling(WW * scale), wh = (int)Math.Ceiling(WH * scale);
            LayeredWindow.FreeCanvas(wcanvas);
            wcanvas = LayeredWindow.NewCanvas(ww, wh);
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

        void PlaceObsWindow()
        {
            Point p = new Point(cfg.ObsX, cfg.ObsY);
            bool ok = false;
            if (cfg.ObsX != int.MinValue)
                foreach (Screen s in Screen.AllScreens)
                    if (s.WorkingArea.IntersectsWith(new Rectangle(p, new Size(80, 80)))) ok = true;
            if (!ok)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                p = new Point(wa.Left + 40, wa.Top + 40);
            }
            obsWin.Location = p;
        }

        void SetObsMode(int mode)
        {
            cfg.ObsMode = mode;
            if (mode > 0)
            {
                if (away) { away = false; walker.Hide(); }
                obsWin.Chroma = ObsColors[mode];
                obsWin.ClientSize = ObsSize();
                PlaceObsWindow();
                if (!obsWin.Visible) obsWin.Show();
                obsWin.Invalidate();
            }
            else if (obsWin.Visible)
            {
                if (obsWin.WindowState == FormWindowState.Normal) { cfg.ObsX = obsWin.Left; cfg.ObsY = obsWin.Top; }
                obsWin.Hide();
            }
            SyncMenu();
            SaveCfg();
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
            exMeeting = ParseList(cfg.AppMeeting); exDesain = ParseList(cfg.AppDesain); exBaca = ParseList(cfg.AppBaca); exAI = ParseList(cfg.AppAI);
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
                cfg.AppMeeting = f.AppMeeting; cfg.AppDesain = f.AppDesain; cfg.AppBaca = f.AppBaca; cfg.AppAI = f.AppAI;
                LoadExtraApps();
                cfg.ChatKey = f.ChatKey;
                cfg.EmoteKey = f.EmoteKey;
                cfg.PapanMulai = f.PapanMulai; cfg.BrbKet = f.BrbKet; cfg.BrbMin = f.BrbMin; cfg.PapanEnding = f.PapanEnding; cfg.Lagu = f.Lagu; cfg.Kaget = f.Kaget; cfg.AksSemanggi = f.AksSemanggi;
                if (IsHandleCreated) RegisterEmoteKeys();
                cfg.Lebaran = f.Lebaran; cfg.Buka = f.Buka; momenDay = DateTime.MinValue; // tanggal Lebaran / jam buka diedit manual
                if (IsHandleCreated) RegisterChatKey();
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
                    if (down && !heldL.ContainsKey(vk)) { heldL[vk] = DateTime.Now; heldR[vk] = DateTime.Now; Hit(2, true); ReactKey(vk); }
                    if (up) { heldL.Remove(vk); heldR.Remove(vk); }
                }
                else
                {
                    Dictionary<int, DateTime> held = IsLeftKey(vk) ? heldL : heldR;
                    if (down && !held.ContainsKey(vk)) { held[vk] = DateTime.Now; Hit(held == heldL ? 0 : 1, true); ReactKey(vk); }
                    if (up) held.Remove(vk);
                }
            }
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        static bool IsModKey(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x14 || vk == 0x5B || vk == 0x5C || (vk >= 0xA0 && vk <= 0xA5);
        }

        void ReactKey(int vk)
        {
            DateTime now = DateTime.Now;
            bool ctrl = heldL.ContainsKey(0xA2) || heldR.ContainsKey(0xA3) || heldL.ContainsKey(0x11) || heldR.ContainsKey(0x11);
            if (ctrl && (vk == 0x43 || vk == 0x56)) // Ctrl+C / Ctrl+V
            {
                copyPeekUntil = now.AddSeconds(0.75);
                backStreak = 0;
                return;
            }
            if (vk == 0x08) // Backspace beruntun
            {
                backStreak = (now - lastBack).TotalSeconds < 1.3 ? backStreak + 1 : 1;
                lastBack = now;
                if (backStreak >= 4) frustratedUntil = now.AddSeconds(1.8);
                return;
            }
            if (vk == 0x0D && act == Act.AI) aiSent = now; // kirim pertanyaan ke AI -> robot mikir
            if (vk == 0x0D) // Enter setelah ketik panjang
            {
                if (burstKeys >= 12 && (now - lastBurstKey).TotalSeconds < 3.5) proudUntil = now.AddSeconds(1.2);
                burstKeys = 0;
                backStreak = 0;
                return;
            }
            if (!IsModKey(vk))
            {
                backStreak = 0;
                burstKeys = (now - lastBurstKey).TotalSeconds < 3.5 ? burstKeys + 1 : 1;
                lastBurstKey = now;
            }
        }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (cfg.Mouse && (msg == 0x201 || msg == 0x204)) Hit(1, false); // klik kiri / kanan -> tangan kanan
                else if (msg == 0x020A) OnWheel(Marshal.ReadInt32(lParam, 8) >> 16); // scroll roda mouse
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        void OnWheel(int delta)
        {
            DateTime now = DateTime.Now;
            if ((now - lastInput).TotalMinutes >= WelcomeAfterMin) welcomePending = true;
            lastInput = now;
            lastScroll = now;
            scrollAnimUntil = now.AddMilliseconds(320);
            if (delta != 0) scrollDir = delta > 0 ? -1 : 1; // scroll ke bawah = arah baca turun (+1)
            if (away && wState != Walk.Pulang) wState = Walk.Pulang;
        }

        void Hit(int side, bool count)
        {
            DateTime now = DateTime.Now;
            if ((now - lastInput).TotalMinutes >= WelcomeAfterMin) welcomePending = true; // lama pergi -> siapkan sambutan
            lastInput = now;
            lastRealInput = now;
            if (count) { cfg.Total++; lastKey = now; }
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
            bool meetTitle = browser && (title.StartsWith("meet - ") || ContainsAny(title, Apps.MeetingTitles));
            bool cc = In(name, Apps.Terminals) && Apps.IsClaudeCodeTitle(title) && ClaudeRunning(); // Claude Code di terminal
            bool ccWork = cc && Apps.CCWorking(title);
            if (ccWork && !ccBusy) ccBusySince = DateTime.Now;
            ccActive = cc; ccBusy = ccWork;
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd")
                a = Act.Ngetik;
            else if (In(name, Apps.Meeting) || exMeeting.Contains(name) || meetTitle)
                a = Act.Meeting;
            else if (In(name, Apps.Musik) || exMusik.Contains(name) || title.Contains("youtube music")
                     || (musicTitle && !ContainsAny(title, Apps.VideoTitles)))
                m = true;                       // aplikasi / situs musik -> ngetik + headphone
            else if (In(name, Apps.Nonton) || exNonton.Contains(name) || (browser && ContainsAny(title, Apps.VideoTitles)))
            {
                a = Act.Nonton;
                m = musicTitle;                 // video musik (M/V, lirik, playlist...) -> nonton + headphone
            }
            else if (In(name, Apps.Game) || exGame.Contains(name) || ContainsAny(path, Apps.GamePaths))
                a = Act.Game;
            else if (In(name, Apps.AI) || exAI.Contains(name) || (browser && ContainsAny(title, Apps.AITitles)) || cc)
                a = Act.AI;
            else if (In(name, Apps.Desain) || exDesain.Contains(name) || (browser && ContainsAny(title, Apps.DesainTitles)))
                a = Act.Desain;
            else if (In(name, Apps.Baca) || exBaca.Contains(name)
                     || (browser && (title.Contains(".pdf") || ((DateTime.Now - lastScroll).TotalSeconds < 20 && (DateTime.Now - lastKey).TotalSeconds > 3))))
                a = Act.Baca;
            else if (In(name, Apps.Laptop) || exLaptop.Contains(name))
                a = Act.Laptop;
            else if (!browser && !In(name, Apps.NotGame) && IsFullscreen(fg))
                a = Act.Game;

            autoAct = a;
            fgMusic = m;
            detected = (name.Length > 0 ? name : "?") + "  →  " + ActName[(int)a] + (m ? " + musik" : "");
        }

        // ---------------- ngobrol sama AI ----------------
        // fase: 0 = kamu ngetik (robot mendengarkan), 1 = AI mikir, 2 = AI menjawab, 3 = kamu baca / santai
        DateTime aiSent = DateTime.MinValue, ccBusySince = DateTime.MinValue, claudeCheck = DateTime.MinValue;
        bool ccActive = false, ccBusy = false, claudeOn = false;

        int AIPhase(DateTime now)
        {
            bool typing = (now - lastKey).TotalSeconds < 1.5;
            if (ccActive) // Claude Code: judul terminal yang memberi tahu sedang bekerja atau tidak
            {
                if (ccBusy) return (now - ccBusySince).TotalSeconds % 10 < 4 ? 1 : 2;
                return typing ? 0 : 3;
            }
            double s = (now - aiSent).TotalSeconds; // aplikasi / browser: ditebak dari Enter & lama diam
            if (s < 2.8 && !(typing && s > 0.5)) return 1;
            if (typing) return 0;
            return s < 11 ? 2 : 3;
        }

        static bool AITos(int ph, float t) { return ph == 3 && t % 18f < 1.4f; } // sesekali tos sama robot

        // proses claude.exe jalan? (dicek paling sering tiap 5 detik)
        bool ClaudeRunning()
        {
            if ((DateTime.Now - claudeCheck).TotalSeconds < 5) return claudeOn;
            claudeCheck = DateTime.Now;
            Process[] ps = Process.GetProcessesByName("claude");
            claudeOn = ps.Length > 0;
            foreach (Process p in ps) p.Dispose();
            return claudeOn;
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

        // judul jendela Spotify = "Artis - Lagu" saat diputar, "Spotify ..." saat berhenti -> "" kalau tidak ada lagu
        static string SpotifyTitle()
        {
            string on = "";
            Process[] ps = Process.GetProcessesByName("Spotify");
            foreach (Process p in ps)
            {
                try
                {
                    string t = p.MainWindowTitle;
                    if (t.Length > 0 && !t.StartsWith("Spotify") && t != "Advertisement") on = t;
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
            DateTime bkAt;
            if (heldR.TryGetValue(0x08, out bkAt) && (now - bkAt).TotalSeconds > 0.7)
                frustratedUntil = now.AddSeconds(1.1);
            while (recent.Count > 0 && (now - recent.Peek()).TotalSeconds > 1) recent.Dequeue();

            if (frame % 15 == 0) Detect();
            if (frame % 3 == 1 && cfg.Kaget > 0) CheckStartle(now);
            if (frame % 15 == 5)
            {
                float peak = AudioMeter.Peak();               // -1 = tidak bisa dibaca -> anggap ada suara
                if (peak < 0 || peak > 0.003f) lastSound = now;
            }
            if (frame % 60 == 0)
            {
                string st = testSong ?? SpotifyTitle();
                if (st != songTitle) { songTitle = st; if (st.Length > 0) songNew = now; }
                spotifyOn = st.Length > 0;
            }
            if (frame % 60 == 20) browserMusic = ScanBrowsersForMusic();
            if (frame % 60 == 30) CheckSettingsFile();
            if (frame % 60 == 40) CheckBattery(now);
            UpdateScene(now);
            if (frame % 900 == 0) SaveCfg(); // simpan tiap ~30 detik

            act = modeOverride >= 0 ? (Act)modeOverride : cfg.Mode >= 0 ? (Act)cfg.Mode : autoAct;
            bool soundOn = (now - lastSound).TotalSeconds < 4;  // lagu di-pause -> headphone dilepas
            music = act != Act.Meeting && (cfg.Headphone == 1 || (cfg.Headphone == 0 && (spotifyOn || (soundOn && (fgMusic || browserMusic)))));

            bool obsActive = cfg.ObsMode > 0 && obsWin != null && obsWin.Visible;
            double idle = (now - lastInput).TotalSeconds;
            bool lazy = act == Act.Ngetik || act == Act.Laptop || (act == Act.Baca && idle > 60) || (act == Act.AI && idle > 60); // nonton, game, meeting, desain, baca & AI aktif tetap di meja
            if (!away && cfg.Walk && lazy && !obsActive && scene == 0 && !Live && idle > WanderAfterSeconds && Visible && !wasNear) StartWalk(now);
            bool sleeping = !away && !cfg.Walk && lazy && scene == 0 && !Live && idle > SleepAfterSeconds && !wasNear;
            UpdateTrick(now, idle);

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

            if (Visible || obsActive)
            {
                // kucing lagi jalan-jalan: meja kosong jarang berubah -> cukup 10 fps (kecuali judul lagu sedang berjalan)
                if (!away || frame % 3 == 0 || (SongShown && songScroll)) RenderHome(now, sleeping);
                if (Visible && away) RenderWalker(now);
            }

            // hemat CPU: kecepatan gambar menyesuaikan keadaan
            //   disembunyikan (OBS mati) -> 4 fps (cuma cek logika, tidak menggambar)
            //   tidur                                   -> 10 fps
            //   diam lama di meja                       -> 15 fps
            //   selain itu                              -> 30 fps
            //   timer live, papan BRB, label lagu yang muat -> tidak memaksa 30 fps (cukup 10-15 fps)
            bool busy = MouseActive(now) || music || now < bubbleEnd || now < welcomeStart.AddSeconds(WelcomeDur) || now < petUntil || (now - lastScroll).TotalSeconds < 1
                        || now < scrollAnimUntil || now < frustratedUntil || now < proudUntil || now < copyPeekUntil || now < plugUntil
                        || (now - emoteStart).TotalSeconds < EmoteDur || scene == 1 || scene == 3 || trick > 0 || (SongShown && (songScroll || (now - songNew).TotalSeconds < 1.5));
            int iv = (!Visible && !obsActive) ? 250
                   : (sleeping || (away && wState == Walk.Tidur)) && !busy ? 100
                   : ((!away && idle > 20) || (away && wState == Walk.Diam && !chasing && !wIdleAct && !wPerched)) && !busy ? 66
                   : 33;
            if (timer.Interval != iv) timer.Interval = iv;
            UpdateChatTyping(now);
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
            float tx = 0f, ty = act == Act.Game ? 0.6f : act == Act.Nonton ? -0.4f : act == Act.Baca ? 0.45f : 0f; // lirikan bawaan tiap aktivitas
            bool near = false;

            bool obs = obsWin != null && obsWin.Visible;
            if (!away && (Visible || obs) && !sleeping)
            {
                Point refPt = Visible ? Location : obsWin.PointToScreen(new Point(0, ObsTop));
                if (fast) { tx = 0f; ty = 1f; }  // lagi ngetik cepat -> lihat keyboard
                else if (act == Act.Baca && (now - lastScroll).TotalSeconds < 0.35) { tx = 0f; ty = scrollDir * 0.4f; }
                else if (mouse) Aim(lastMouse.X - (refPt.X + 130 * scale), lastMouse.Y - (refPt.Y + 80 * scale), 40 * scale, out tx, out ty);
                else if (act == Act.Baca) tx = (float)Math.Sin((now - startTime).TotalSeconds * 1.4) * 0.45f; // mata menyusuri baris bacaan

                if (Visible)
                {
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
            bool dnd = act == Act.Meeting || (obsWin != null && obsWin.Visible) || scene > 0; // mode Jangan Ganggu saat meeting, stream OBS, atau papan scene
            if (dnd)
            {
                welcomePending = false;
                if (now < bubbleEnd && !bubbleIsChat) bubbleEnd = now; // chat dari kamu tetap tampil
            }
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

            if (!Visible || dnd) return;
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
            if (SayMomen(now, today)) return;
            if (IsPagi(m) && cfg.LastPagi != today) GreetPagi(now);
            else if (IsSiang(m) && cfg.LastSiang != today && GetMomen(now) != Momen.Ramadan) GreetSiang(now); // lagi puasa: tidak ngajak makan siang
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

        // ---------------- momen (hari besar) & baterai ----------------
        enum Momen { None, TahunBaru, Ramadan, Lebaran, Agustusan, Natal }
        static string testMomen = null;   // --tes-tahunbaru / --tes-sahur / --tes-ngabuburit / --tes-buka / --tes-lebaran / --tes-17an / --tes-natal
        DateTime momenDay = DateTime.MinValue;
        Momen momenCache = Momen.None;

        Momen GetMomen(DateTime now)
        {
            if (testMomen != null)
                switch (testMomen)
                {
                    case "tahunbaru": return Momen.TahunBaru;
                    case "lebaran": return Momen.Lebaran;
                    case "17an": return Momen.Agustusan;
                    case "natal": return Momen.Natal;
                    default: return Momen.Ramadan; // sahur / ngabuburit / buka
                }
            if (!cfg.Momen) return Momen.None;
            if (now.Date != momenDay) { momenDay = now.Date; momenCache = CalcMomen(now.Date); } // dihitung sekali sehari
            return momenCache;
        }

        Momen CalcMomen(DateTime d)
        {
            if (d.Month == 1 && d.Day == 1) return Momen.TahunBaru;
            if (d.Month == 8 && d.Day == 17) return Momen.Agustusan;
            if (d.Month == 12 && d.Day >= 24 && d.Day <= 26) return Momen.Natal;
            int h = Hijri(d);
            if (h / 100 == 10 && h % 100 <= 2) return Momen.Lebaran; // 1-2 Syawal
            if (h / 100 == 9) return Momen.Ramadan;
            return Momen.None;
        }

        // bulan*100 + tanggal Hijriah (0 = tidak diketahui). Tanggal Lebaran manual di settings.ini didahulukan.
        int Hijri(DateTime d)
        {
            bool manual = false;
            foreach (string part in cfg.Lebaran.Split(','))
            {
                DateTime leb;
                if (!DateTime.TryParseExact(part.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out leb)) continue;
                int diff = (d - leb.Date).Days;
                if (diff >= 0 && diff < 2) return 1000 + diff + 1;   // 1-2 Syawal
                if (diff >= -30 && diff < 0) return 900 + 31 + diff; // Ramadan = 30 hari sebelum Lebaran
                if (leb.Year == d.Year) manual = true;
            }
            if (manual) return 0;
            try { UmAlQuraCalendar c = new UmAlQuraCalendar(); return c.GetMonth(d) * 100 + c.GetDayOfMonth(d); }
            catch { return 0; } // di luar jangkauan kalender
        }

        int BukaMin()
        {
            string[] hm = cfg.Buka.Split(':', '.');
            int h, m = 0;
            if (int.TryParse(hm[0].Trim(), out h) && h >= 0 && h < 24)
            {
                if (hm.Length > 1) int.TryParse(hm[1].Trim(), out m);
                return h * 60 + Math.Max(0, Math.Min(59, m));
            }
            return 18 * 60;
        }

        // fase Ramadan: sahur (03.00-04.30), ngabuburit (75 menit sebelum buka), buka (40 menit setelah maghrib)
        string RamadanPhase(DateTime now)
        {
            if (testMomen == "sahur" || testMomen == "ngabuburit" || testMomen == "buka") return testMomen;
            int m = Clock(now), b = BukaMin();
            if (m >= 180 && m < 270) return "sahur";
            if (m >= b - 75 && m < b) return "ngabuburit";
            if (m >= b && m < b + 40) return "buka";
            return null;
        }

        // aksesoris kepala hari besar (dipakai di meja dan saat jalan-jalan)
        void ApplyMomen(Face f, DateTime now)
        {
            switch (GetMomen(now))
            {
                case Momen.TahunBaru: f.PartyHat = true; break;
                case Momen.Natal: f.SantaHat = true; break;
                case Momen.Lebaran: f.Peci = true; break;
                case Momen.Agustusan: f.Headband = true; break;
            }
        }

        // ucapan hari besar: sekali per kunci per hari (Ramadan: sahur, ngabuburit & buka masing-masing sekali)
        bool SayMomen(DateTime now, string today)
        {
            Momen mo = GetMomen(now);
            if (mo == Momen.None || away) return false;
            string key = mo == Momen.Ramadan ? RamadanPhase(now) : mo.ToString();
            if (key == null) return false;
            string head = today + ":";
            if (!cfg.LastMomen.StartsWith(head)) cfg.LastMomen = head;
            if (("," + cfg.LastMomen.Substring(head.Length) + ",").Contains("," + key + ",")) return false;
            cfg.LastMomen += (cfg.LastMomen.Length > head.Length ? "," : "") + key;
            SaveCfg();
            switch (key)
            {
                case "TahunBaru":
                    welcomeStart = now; // lompat-lompat + konfeti
                    Say(Pick("Selamat Tahun Baru " + now.Year + "! Semoga tahun ini lebih seru & lancar~", "Happy New Year!! " + now.Year + " pasti lebih keren!"),
                        "🎉", Palette.C(0xFF5C8A), 7, false);
                    break;
                case "Agustusan":
                    welcomeStart = now;
                    Say("Dirgahayu Republik Indonesia ke-" + (now.Year - 1945) + "! Merdeka!!", "★", Palette.C(0xE5262E), 7, false);
                    break;
                case "Natal":
                    Say(Pick("Selamat Natal! Semoga hangat & bahagia bareng orang tersayang~", "Merry Christmas! Jangan lupa makan kue yang banyak ya~"),
                        "🎄", Palette.C(0x2A9D8F), 7, false);
                    break;
                case "Lebaran":
                    welcomeStart = now;
                    Say(Pick("Selamat Idul Fitri! Mohon maaf lahir dan batin ya~", "Minal aidin wal faizin! Ketupatnya aku sisain satu~"),
                        "🙏", Palette.C(0x2A9D8F), 8, false);
                    break;
                case "sahur":
                    Say(Pick("Sahur! Sahuuur~ Makan & minum yang cukup ya.", "Hoaam... sahur dulu yuk, biar kuat puasanya!"), "☾", Palette.C(0x5B7FDB), 8, false);
                    break;
                case "ngabuburit":
                    Say(Pick("Ngabuburit dulu~ Bentar lagi buka, semangat!", "Tinggal sebentar lagi buka... aku udah nyiapin kurma!"), "☾", Palette.C(0xF4A300), 7, false);
                    break;
                case "buka":
                    Say(Pick("Alhamdulillah, waktunya buka! Yang manis-manis dulu~", "Buka puasa! Es tehnya udah aku siapin~"), "☾", Palette.C(0xE76F51), 8, false);
                    break;
            }
            return true;
        }

        // baterai: lemas kalau <= 20% & tidak dicas, kaget senang kalau charger dicolok
        bool batLow = false, batWarned = false, lastOnline = true;
        DateTime plugUntil = DateTime.MinValue, testBatUntil = DateTime.MinValue;
        int testBat = 0; // --tes-baterai: 1 = pura-pura lemah 10 detik, lalu pura-pura dicolok

        void CheckBattery(DateTime now)
        {
            bool has, online; float pct;
            if (testBat == 1 && now < testBatUntil) { has = true; online = false; pct = 0.12f; }
            else if (testBat == 1) { has = true; online = true; pct = 0.12f; testBat = 0; }
            else
            {
                PowerStatus ps = SystemInformation.PowerStatus;
                BatteryChargeStatus st = ps.BatteryChargeStatus;
                has = st != BatteryChargeStatus.Unknown && (st & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1f;
                online = ps.PowerLineStatus != PowerLineStatus.Offline;
                pct = ps.BatteryLifePercent;
            }
            bool wasOnline = lastOnline;
            lastOnline = online;
            if (!cfg.Baterai || !has) { batLow = false; return; }
            bool canTalk = Visible && !away && act != Act.Meeting && !(obsWin != null && obsWin.Visible) && now >= bubbleEnd;
            if (online && !wasOnline) // charger baru dicolok
            {
                plugUntil = now.AddSeconds(3);
                if (batLow && canTalk) Say(Pick("Makasih chargernya! Semangat lagi~", "Nyam, setrum! Udah seger lagi!"), "⚡", Palette.C(0xF4A300), 4, false);
            }
            batLow = !online && pct <= 0.20f;
            if (!batLow) batWarned = false;
            else if (!batWarned && canTalk)
            {
                batWarned = true;
                string p = (int)Math.Round(pct * 100) + "%";
                Say(Pick("Baterai tinggal " + p + "... lemes nih, colokin charger dong~", "Aku lowbat... eh, laptopnya juga! Tinggal " + p + "."),
                    "🔋", Palette.C(0xE5262E), 7, false);
            }
        }

        // ---------------- balon chat ----------------
        LayeredWindow bubbleWin;
        Bitmap bubbleBmp;
        string bubbleText = "", bubbleIcon = "";
        Color bubbleIconColor;
        DateTime bubbleStart = DateTime.MinValue, bubbleEnd = DateTime.MinValue;
        bool bubbleIsBreak = false;
        bool bubbleIsChat = false;   // balon berisi chat dari kamu (kotak chat stream)
        int typingPhase = -1;        // >= 0: balon "lagi ngetik" (titik-titik), nilainya = titik yang sedang naik

        void Say(string text, string icon, Color iconColor, double seconds, bool isBreak)
        {
            DateTime now = DateTime.Now;
            // balon yang sudah tampil penuh langsung diganti isinya, tanpa animasi muncul lagi
            bool showing = now < bubbleEnd && (now - bubbleStart).TotalSeconds > 0.25 && (bubbleEnd - now).TotalSeconds > 0.4;
            bubbleText = text; bubbleIcon = icon; bubbleIconColor = iconColor; bubbleIsBreak = isBreak;
            bubbleIsChat = false; typingPhase = -1;
            bubbleStart = showing ? now.AddSeconds(-1) : now; bubbleEnd = now.AddSeconds(seconds);
            DropBubble();
        }

        void DropBubble() { if (bubbleBmp != null) { bubbleBmp.Dispose(); bubbleBmp = null; } }

        float BubbleAlpha(DateTime now)
        {
            double inT = (now - bubbleStart).TotalSeconds, outT = (bubbleEnd - now).TotalSeconds;
            return (float)Math.Max(0, Math.Min(1, Math.Min(inT / 0.25, outT / 0.4)));
        }

        // ---------------- chat stream (ngobrol lewat ketikan) ----------------
        const int ChatHotkeyId = 1;
        ChatBox chatBox;
        string chatKeyReg = null;
        bool chatKeyOk = false;
        DateTime chatOpened;

        // "Ctrl+Alt+C", "Ctrl+Shift+Enter", "Alt+F9", ... -> modifier & virtual key untuk RegisterHotKey
        static bool ParseHotkey(string s, out int mods, out int vk)
        {
            mods = 0; vk = 0;
            foreach (string part in s.Split('+'))
            {
                string p = part.Trim().ToLowerInvariant();
                if (p.Length == 0) continue;
                if (p == "ctrl" || p == "control") mods |= 2;
                else if (p == "alt") mods |= 1;
                else if (p == "shift") mods |= 4;
                else if (p == "win") mods |= 8;
                else if (p.Length == 1 && char.IsLetterOrDigit(p[0])) vk = char.ToUpperInvariant(p[0]);
                else if (p == "spasi" || p == "space") vk = 0x20;
                else
                {
                    Keys k;
                    if (!Enum.TryParse(part.Trim(), true, out k)) return false;
                    vk = (int)k;
                }
            }
            return vk != 0 && mods != 0;
        }

        bool ChatKeyOff { get { string k = cfg.ChatKey.Trim().ToLowerInvariant(); return k.Length == 0 || k == "mati" || k == "off"; } }

        void RegisterChatKey()
        {
            if (chatKeyReg == cfg.ChatKey) return;
            Native.UnregisterHotKey(Handle, ChatHotkeyId);
            chatKeyReg = cfg.ChatKey; chatKeyOk = false;
            if (!ChatKeyOff)
            {
                int mods, vk;
                string err = null;
                if (!ParseHotkey(cfg.ChatKey, out mods, out vk)) err = "ChatKey \"" + cfg.ChatKey + "\" tidak dikenal. Contoh: Ctrl+Alt+C";
                else if (!(chatKeyOk = Native.RegisterHotKey(Handle, ChatHotkeyId, mods | 0x4000, vk))) // 0x4000 = MOD_NOREPEAT
                    err = cfg.ChatKey + " sudah dipakai aplikasi lain. Ganti ChatKey di settings.ini.";
                if (err != null && tray != null) tray.ShowBalloonTip(6000, "Chat stream", err, ToolTipIcon.Warning);
            }
            if (miChat != null) SyncMenu();
        }

        // ---------------- emote cepat (EmoteKey + 1..5) ----------------
        const int EmoteHotkeyBase = 11;
        const double EmoteDur = 2.6;
        static readonly string[] EmoteName = { "Tepuk tangan", "Kaget", "Ketawa", "Sedih", "GG!" };
        int emoteKind = 0;
        DateTime emoteStart = DateTime.MinValue;
        string emoteKeyReg = null;
        bool emoteKeyOk = false;

        bool EmoteKeyOff { get { string k = cfg.EmoteKey.Trim().ToLowerInvariant(); return k.Length == 0 || k == "mati" || k == "off"; } }

        void RegisterEmoteKeys()
        {
            if (emoteKeyReg == cfg.EmoteKey) return;
            for (int i = 0; i < EmoteKeys.Length; i++) Native.UnregisterHotKey(Handle, EmoteHotkeyBase + i);
            emoteKeyReg = cfg.EmoteKey; emoteKeyOk = false;
            if (EmoteKeyOff) return;
            int mods, vk, ok = 0;
            string err = null;
            if (!ParseHotkey(cfg.EmoteKey + "+1", out mods, out vk)) err = "EmoteKey \"" + cfg.EmoteKey + "\" tidak dikenal. Contoh: Ctrl+Alt";
            else
            {
                for (int i = 0; i < EmoteKeys.Length; i++) if (Native.RegisterHotKey(Handle, EmoteHotkeyBase + i, mods | 0x4000, EmoteKeys[i])) ok++;
                emoteKeyOk = ok == EmoteKeys.Length;
                if (!emoteKeyOk) err = "Sebagian " + cfg.EmoteKey + "+1..5 sudah dipakai aplikasi lain. Ganti EmoteKey di settings.ini.";
            }
            if (err != null && tray != null) tray.ShowBalloonTip(6000, "Emote", err, ToolTipIcon.Warning);
        }

        // 1 tepuk tangan, 2 kaget, 3 ketawa, 4 sedih, 5 GG (lompat + konfeti)
        void Emote(int k)
        {
            DateTime now = DateTime.Now;
            emoteKind = k; emoteStart = now;
            if (k == 5) welcomeStart = now;
        }

        // ---------------- atraksi saat sepi (cuma saat timer live menyala) ----------------
        // kamu diam > 45 detik -> atraksi acak ~6 detik, lalu jeda 40-70 detik. Langsung berhenti begitu kamu aktif lagi.
        static readonly string[] TrickName = { "", "Yo-yo", "Juggling", "Gelembung sabun", "Halo penonton", "Tidur ayam" };
        const double TrickDur = 6.0, TrickIdle = 45;
        int trick = 0;
        bool trickTest = false; // --tes-atraksi: semua atraksi bergiliran terus
        DateTime trickStart = DateTime.MinValue, trickNext = DateTime.MinValue;

        float TrickP(DateTime now) { return (float)Math.Max(0, Math.Min(1, (now - trickStart).TotalSeconds / TrickDur)); }

        void UpdateTrick(DateTime now, double idle)
        {
            if (trick > 0)
            {
                bool done = (now - trickStart).TotalSeconds >= TrickDur;
                if (trickTest) { if (done) { trick = trick % 5 + 1; trickStart = now; } return; }
                if (done || idle < 1 || !Live || away || scene > 0) { trick = 0; trickNext = now.AddSeconds(40 + rnd.Next(31)); }
                return;
            }
            if (!Live || away || scene > 0 || idle < TrickIdle || now < trickNext || (now - emoteStart).TotalSeconds < EmoteDur) return;
            trick = 1 + rnd.Next(5);
            trickStart = now;
        }

        // condong ke kamera (atraksi "halo penonton"): kucing membesar dari tengah meja
        static void Lean(Graphics g, float k)
        {
            float s = 1f + 0.16f * k;
            g.TranslateTransform(130, 150); g.ScaleTransform(s, s); g.TranslateTransform(-130, -150);
        }

        static float LeanK(float tp) { float k = tp < 0.15f ? tp / 0.15f : tp > 0.85f ? (1 - tp) / 0.15f : 1f; return k * k * (3 - 2 * k); }

        // tangan & barang atraksi (menggantikan pose aktivitas)
        void DrawTrick(Graphics g, DateTime now, float t, float hy, PointF ls, PointF rs)
        {
            float tp = TrickP(now);
            PointF lp = P(100, 140), rp = P(160, 140);
            switch (trick)
            {
                case 1: // yo-yo: naik-turun dari tangan kanan, di akhir nyangkut
                    {
                        bool stuck = tp > 0.78f;
                        rp = P(178, 112 + (stuck ? 0 : (float)Math.Sin(t * 4.8) * 2.5f));
                        float L = stuck ? 40 : 6 + 36 * (float)Math.Abs(Math.Sin(t * 2.4));
                        PointF yo = P(rp.X + (stuck ? 3 : 0), rp.Y + 6 + L);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, false, false);
                        using (Pen st = RoundPen(Palette.C(0x5A4636), 1.3f))
                        {
                            if (stuck) g.DrawBezier(st, rp.X, rp.Y + 4, rp.X + 9, rp.Y + 18, rp.X - 7, rp.Y + 30, yo.X, yo.Y - 7);
                            else g.DrawLine(st, rp.X, rp.Y + 4, yo.X, yo.Y - 6);
                        }
                        using (Pen o = RoundPen(Palette.C(0x8A1E2A), 1.8f)) FillDrawEllipse(g, Palette.C(0xE63946), o, yo.X - 7, yo.Y - 7, 14, 14);
                        using (Pen r = RoundPen(Color.FromArgb(200, 255, 255, 255), 1.6f))
                        {
                            float a = stuck ? 0 : t * 900;
                            g.DrawArc(r, yo.X - 4, yo.Y - 4, 8, 8, a, 120);
                        }
                        DrawPaw(g, rp, false, false);
                        if (stuck)
                        {
                            Glyph(g, "eh nyangkut...", 12, Color.FromArgb(230, 0x6B, 0x77, 0x85), 150, 6);
                            using (Pen sc = RoundPen(Color.FromArgb(160, 0x6B, 0x77, 0x85), 1.4f)) // benang kusut
                                g.DrawBezier(sc, yo.X - 8, yo.Y - 12, yo.X + 10, yo.Y - 20, yo.X - 10, yo.Y - 24, yo.X + 6, yo.Y - 14);
                        }
                    }
                    return;

                case 2: // juggling: tiga biji (hamster) / ikan kecil (kucing) melayang di atas kepala
                    {
                        float bounceL = (float)Math.Abs(Math.Sin(t * 5.2)) * 8f, bounceR = (float)Math.Abs(Math.Sin(t * 5.2 + 1.6)) * 8f;
                        lp = P(108, 116 - bounceL); rp = P(152, 116 - bounceR);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, false, false); DrawPaw(g, rp, false, false);
                        for (int i = 0; i < 3; i++)
                        {
                            double th = (t * 0.9 + i / 3.0) * Math.PI * 2;
                            float x = 130 + 36 * (float)Math.Cos(th), y = 34 + hy - 24 * (float)Math.Sin(th);
                            DrawJuggleItem(g, x, y, (float)(th * 57.3));
                        }
                        if (tp > 0.85f) Glyph(g, "ta-da!", 15, Color.FromArgb(240, 0xF4, 0xA3, 0x00), 182, 10);
                    }
                    return;

                case 3: // gelembung sabun: tongkat tiup di tangan kiri, gelembung melayang lalu pecah
                    {
                        lp = P(100, 122);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, rp, false, false);
                        PointF ring = P(110, 106 + hy); // di depan mulut
                        using (Pen stick = RoundPen(Palette.C(0x3A86FF), 2.2f)) { g.DrawLine(stick, lp.X, lp.Y, ring.X - 2, ring.Y + 6); g.DrawEllipse(stick, ring.X - 6, ring.Y - 6, 12, 12); }
                        DrawPaw(g, lp, false, false);
                        for (int i = 0; i < 6; i++)
                        {
                            float life = (float)((t * 0.45 + i / 6.0) % 1.0);
                            float dir = i % 2 == 0 ? -1f : 1f;
                            float x = ring.X - 8 - life * (34 + i * 9) + dir * life * 6f + (float)Math.Sin(t * 2.2 + i) * 5f * life; // melayang ke kiri, menjauhi wajah
                            float y = ring.Y - 2 - life * (56 + i * 7);
                            float r = 3.5f + life * 6f;
                            if (life > 0.93f) // pecah
                                using (Pen pp = RoundPen(Color.FromArgb(170, 0x7F, 0xC8, 0xF8), 1.4f))
                                    for (int k = 0; k < 4; k++)
                                    {
                                        double a = k * Math.PI / 2 + 0.6;
                                        g.DrawLine(pp, x + (float)Math.Cos(a) * r * 0.6f, y + (float)Math.Sin(a) * r * 0.6f, x + (float)Math.Cos(a) * r * 1.2f, y + (float)Math.Sin(a) * r * 1.2f);
                                    }
                            else
                            {
                                int al = (int)(200 * Math.Min(1f, (1 - life) * 3f));
                                using (SolidBrush b = new SolidBrush(Color.FromArgb(al / 4, 0x9B, 0xD8, 0xFF))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
                                using (Pen o = new Pen(Color.FromArgb(al, 0x7F, 0xC8, 0xF8), 1.3f)) g.DrawEllipse(o, x - r, y - r, r * 2, r * 2);
                                using (SolidBrush hl = new SolidBrush(Color.FromArgb(al, 255, 255, 255))) g.FillEllipse(hl, x - r * 0.55f, y - r * 0.6f, r * 0.5f, r * 0.4f);
                            }
                        }
                    }
                    return;

                case 4: // halo penonton: condong ke kamera sambil melambai
                    {
                        GraphicsState st = g.Save();
                        Lean(g, LeanK(tp));
                        rp = P(180 + (float)Math.Sin(t * 10) * 7f, 70 + hy);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, false, false); DrawPaw(g, rp, true, false);
                        g.Restore(st);
                        if (tp > 0.18f && tp < 0.85f) Glyph(g, "halo yang nonton~", 14, Color.FromArgb(240, 0xFF, 0x5C, 0x8A), 8, 6);
                    }
                    return;

                default: // tidur ayam: kepala terantuk-antuk, lalu kaget bangun
                    {
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, false, false); DrawPaw(g, rp, false, false);
                        float c = t % 2.6f;
                        if (c >= 2.2f && c < 2.5f) Glyph(g, "!", 20, Color.FromArgb(240, 0xFF, 0x5A, 0x5A), 190, 18 + hy);
                        else DrawZzz(g, t, 184, 46);
                    }
                    return;
            }
        }

        // tidur ayam: seberapa jauh kepala turun (0..9) & lagi kaget bangun?
        static float NodDown(float t, out bool snap)
        {
            float c = t % 2.6f;
            snap = c >= 2.2f && c < 2.5f;
            if (c < 2.2f) { float k = c / 2.2f; return 9f * k * k * (3 - 2 * k); }
            return 9f * Math.Max(0f, 1f - (c - 2.2f) / 0.15f);
        }

        void DrawJuggleItem(Graphics g, float x, float y, float rot)
        {
            GraphicsState s = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(rot);
            if (pal.Kind == 1) // biji bunga matahari
            {
                using (Pen o = RoundPen(Palette.C(0x1E1E1E), 1.4f)) FillDrawEllipse(g, Palette.C(0x3A3A3A), o, -4, -6.5f, 8, 13);
                using (Pen w = RoundPen(Palette.C(0xE8E8E8), 1.2f)) { g.DrawLine(w, -1.5f, -4, -1.5f, 4); g.DrawLine(w, 1.5f, -4, 1.5f, 4); }
            }
            else // ikan kecil
            {
                using (SolidBrush fb = new SolidBrush(Palette.C(0x8EC5FF)))
                using (Pen o = RoundPen(Palette.C(0x3A6EA5), 1.3f))
                {
                    PointF[] tail = { P(5, 0), P(11, -4), P(11, 4) };
                    g.FillPolygon(fb, tail); g.DrawPolygon(o, tail);
                    FillDrawEllipse(g, Palette.C(0x8EC5FF), o, -8, -4, 14, 8);
                }
                using (SolidBrush e = new SolidBrush(Palette.C(0x1E2A3A))) g.FillEllipse(e, -5, -1.5f, 2.4f, 2.4f);
            }
            g.Restore(s);
        }

        // ---------------- kaget sama suara (ledakan / jumpscare di game) ----------------
        // suara dicek tiap ~0,1 dtk; kaget kalau melonjak jauh di atas rata-rata ~3 detik terakhir
        // (musik keras yang terus-menerus tidak bikin kaget). Habis kaget, jeda 20 detik.
        static readonly string[] KagetName = { "Mati", "Peka", "Normal", "Jarang" };
        static readonly float[] KagetJump = { 0f, 0.15f, 0.25f, 0.4f }; // selisih minimal di atas rata-rata
        static readonly string[] KagetWord = { "HIII!", "KAGET!", "WAA!", "AAAA!" };
        float sndAvg = 0f;
        DateTime sndAt = DateTime.MinValue, startleNext = DateTime.MinValue;
        string startleWord = "HIII!";

        void CheckStartle(DateTime now)
        {
            float p = AudioMeter.Peak();
            if (p < 0) return;
            if (sndAt == DateTime.MinValue || (now - sndAt).TotalSeconds > 5) { sndAt = now; sndAvg = p; return; } // baru mulai / lama tidak dicek: jadikan patokan dulu
            double dt = Math.Min(1.0, (now - sndAt).TotalSeconds);
            sndAt = now;
            float jump = KagetJump[cfg.Kaget];
            bool spike = p > sndAvg * 2f + jump;
            sndAvg += (p - sndAvg) * (float)(1 - Math.Exp(-dt / 3.0)); // rata-rata bergerak ~3 detik
            if (!spike || now < startleNext || away || scene > 0 || (now - emoteStart).TotalSeconds < EmoteDur) return;
            startleNext = now.AddSeconds(20);
            Startle();
        }

        void Startle()
        {
            startleWord = KagetWord[rnd.Next(KagetWord.Length)];
            Emote(6);
        }

        // ---------------- papan scene stream (Starting soon / BRB / Ending) ----------------
        // tombol: EmoteKey + 6 starting soon 5 mnt, + 7 BRB 5 mnt, + 8 ending, + 0 tutup papan
        static readonly int[] EmoteKeys = { 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x30, 0x39 }; // 1-5 emote, 6-8 papan, 0 tutup papan, 9 timer live
        static readonly string[] SceneName = { "", "Starting soon", "BRB", "Ending" };
        int scene = 0;                        // 0 tidak ada, 1 starting soon, 2 BRB, 3 ending
        DateTime sceneEnd = DateTime.MinValue; // akhir hitung mundur (MinValue = tanpa timer)
        DateTime sceneDoneClose = DateTime.MaxValue;

        void SetScene(int s, int minutes)
        {
            DateTime now = DateTime.Now;
            scene = s;
            sceneEnd = s > 0 && minutes > 0 ? now.AddMinutes(minutes) : DateTime.MinValue;
            sceneDoneClose = DateTime.MaxValue;
            if (s > 0)
            {
                if (away && wState != Walk.Pulang) wState = Walk.Pulang; // lagi jalan-jalan -> balik ke meja dulu
                bubbleEnd = now; // tutup balon yang sedang tampil
            }
            if (s != 3) liveLast = "";
            if (s == 3) welcomeStart = now; // ending: lompat + melambai
            if (s == 3 && Live) SetLive(false); // ending -> timer live berhenti, durasinya tampil di papan
            if (miScene != null) SyncMenu();
        }

        // BRB karena sholat -> pakai peci & merem tenang (bukan tidur)
        bool BrbSholat { get { return Regex.IsMatch(cfg.BrbKet, "s(h)?[ao]l(l)?at|ibadah", RegexOptions.IgnoreCase); } }

        BrbDialog brbDlg;
        void OpenBrb()
        {
            if (brbDlg != null && !brbDlg.IsDisposed) { brbDlg.Activate(); return; }
            brbDlg = new BrbDialog(cfg.BrbKet, cfg.BrbMin);
            brbDlg.Icon = trayIcon;
            brbDlg.Started = delegate(string ket, int min)
            {
                cfg.BrbKet = ket; cfg.BrbMin = min; SaveCfg();
                SetScene(2, min);
            };
            brbDlg.Show();
            brbDlg.Activate();
        }

        void SceneHotkey(int i)
        {
            if (i == 0) SetScene(1, 5);
            else if (i == 1) SetScene(2, cfg.BrbMin); // pakai keterangan & waktu BRB terakhir
            else if (i == 2) SetScene(3, 0);
            else if (i == 3) SetScene(0, 0);
            else SetLive(!Live);
        }

        // dipanggil dari Tick: starting soon selesai -> "MULAI!" + konfeti, papan tutup sendiri 6 detik kemudian
        void UpdateScene(DateTime now)
        {
            if (scene == 1 && sceneEnd != DateTime.MinValue && now >= sceneEnd && sceneDoneClose == DateTime.MaxValue)
            {
                sceneDoneClose = now.AddSeconds(6);
                welcomeStart = now;
                SetLive(true); // stream mulai -> timer live jalan
            }
            if (now >= sceneDoneClose) SetScene(0, 0);
            UpdateLive(now);
        }

        // teks baris kedua papan: hitung mundur / status
        string SceneTimer(DateTime now, float t)
        {
            if (scene == 3) return liveLast.Length > 0 && t % 6 >= 3 ? "live " + liveLast : "sampai jumpa~";
            if (sceneEnd == DateTime.MinValue) return scene == 2 ? "zzz..." : "siap-siap~";
            TimeSpan left = sceneEnd - now;
            int secs = (int)Math.Ceiling(left.TotalSeconds);
            if (secs > 0) return (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
            if (scene == 1) return "MULAI!";
            return t % 1.2f < 0.8f ? "sebentar lagi..." : "";
        }

        // ===== timer live: LIVE 01:23:45 di meja + pengingat minum tiap jam =====
        DateTime liveStart = DateTime.MinValue; // MinValue = timer mati
        int liveHours = 0;                      // pengingat jam ke-berapa yang sudah muncul
        string liveLast = "";                   // durasi live terakhir, tampil di papan Ending
        bool Live { get { return liveStart != DateTime.MinValue; } }

        void SetLive(bool on)
        {
            DateTime now = DateTime.Now;
            if (on && !Live) { liveStart = now; liveHours = 0; liveLast = ""; }
            else if (!on && Live) { liveLast = LiveText(now); liveStart = DateTime.MinValue; }
            else return;
            cfg.LiveMulai = Live ? liveStart.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : "";
            SaveCfg();
            if (miLive != null) SyncMenu();
        }

        // aplikasi dibuka ulang (build ulang / restart) di tengah stream -> timer lanjut, kalau belum lewat 24 jam
        void RestoreLive()
        {
            DateTime st;
            if (cfg.LiveMulai.Length == 0) return;
            if (DateTime.TryParseExact(cfg.LiveMulai, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out st)
                && st <= DateTime.Now && (DateTime.Now - st).TotalHours < 24)
            {
                liveStart = st;
                liveHours = (int)(DateTime.Now - st).TotalHours; // pengingat yang sudah lewat tidak diulang
            }
            else { cfg.LiveMulai = ""; SaveCfg(); }
        }

        string LiveText(DateTime now)
        {
            TimeSpan d = now - liveStart;
            if (d < TimeSpan.Zero) d = TimeSpan.Zero;
            return ((int)d.TotalHours).ToString("00") + ":" + d.Minutes.ToString("00") + ":" + d.Seconds.ToString("00");
        }

        // tiap genap 1 jam live: ingatkan minum (ditunda selama papan scene tampil)
        void UpdateLive(DateTime now)
        {
            if (!Live || scene > 0) return;
            int h = (int)(now - liveStart).TotalHours;
            if (h <= liveHours) return;
            liveHours = h;
            SayChat(h == 1 ? "Udah 1 jam live! Minum dulu yuk~"
                  : h == 2 ? "2 jam live! Minum & regangin badan dulu~"
                  : "Udah " + h + " jam live! Minum, istirahatin mata juga ya~");
        }

        protected override void WndProc(ref Message m)
        {
            int hk = m.Msg == 0x0312 ? m.WParam.ToInt32() : -1; // WM_HOTKEY
            if (hk >= EmoteHotkeyBase && hk < EmoteHotkeyBase + 5) { Emote(hk - EmoteHotkeyBase + 1); return; }
            if (hk >= EmoteHotkeyBase + 5 && hk < EmoteHotkeyBase + EmoteKeys.Length) { SceneHotkey(hk - EmoteHotkeyBase - 5); return; }
            if (hk == ChatHotkeyId)
            {
                try { OpenChat(); }
                catch (Exception ex) { try { File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now + " " + ex + Environment.NewLine); } catch { } }
                return;
            }
            base.WndProc(ref m);
        }

        void OpenChat()
        {
            if (chatBox == null)
            {
                chatBox = new ChatBox(dpi);
                chatBox.Icon = trayIcon;
                chatBox.Send = SayChat;
            }
            if (chatBox.Visible) { Native.SetForegroundWindow(chatBox.Handle); chatBox.Input.Focus(); return; }
            chatOpened = DateTime.Now;

            // di samping kucing (kiri, kalau mepet ke kanan), kalau kucing disembunyikan: tengah bawah layar
            Size s = chatBox.Size;
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Point p = new Point(wa.Left + (wa.Width - s.Width) / 2, wa.Bottom - s.Height - 40);
            if (Visible)
            {
                wa = Screen.FromRectangle(Bounds).WorkingArea;
                p = new Point(Left - s.Width - 8, Bottom - s.Height - (int)(24 * scale));
                if (p.X < wa.Left) p.X = Right + 8;
            }
            p.X = Math.Max(wa.Left, Math.Min(wa.Right - s.Width, p.X));
            p.Y = Math.Max(wa.Top, Math.Min(wa.Bottom - s.Height, p.Y));
            chatBox.Open(p);
        }

        void SayChat(string text)
        {
            Say(text, "", Color.Empty, Math.Min(15, 4 + text.Length * 0.07), false);
            bubbleIsChat = true;
        }

        // selama kamu ngetik di kotak chat, balon kucing menampilkan titik-titik "lagi ngetik"
        void UpdateChatTyping(DateTime now)
        {
            bool typingBubble = bubbleIsChat && typingPhase >= 0 && now < bubbleEnd;
            if (chatBox != null && chatBox.Visible && chatBox.Input.TextLength > 0)
            {
                if (!typingBubble) { Say("", "", Color.Empty, 1, false); bubbleIsChat = true; }
                int ph = (int)((now - chatOpened).TotalSeconds / 0.3) % 3;
                if (typingPhase != ph) { typingPhase = ph; DropBubble(); }
                bubbleEnd = now.AddSeconds(1);
            }
            else if (typingBubble && bubbleEnd > now.AddSeconds(0.4)) bubbleEnd = now.AddSeconds(0.4); // batal / dihapus semua
        }

        // jendela OBS: ruang kosong di atas kucing untuk balon
        const int ObsHeadroom = 140;
        int ObsTop { get { return (int)Math.Ceiling(ObsHeadroom * scale); } }
        Size ObsSize() { return new Size(canvas.Width, canvas.Height + ObsTop); }

        void DrawObs(Graphics g)
        {
            if (canvas == null) return;
            int top = ObsTop;
            g.DrawImage(canvas, 0, top, canvas.Width, canvas.Height);
            DateTime now = DateTime.Now;
            if (bubbleBmp == null || now >= bubbleEnd) return;
            float a = BubbleAlpha(now);
            int x = (int)(130 * scale - bubbleBmp.Width / 2f), y = (int)(top + 14 * scale - bubbleBmp.Height + (1 - a) * 8 * scale);
            x = Math.Max(0, Math.Min(canvas.Width - bubbleBmp.Width, x));
            y = Math.Max(0, y);
            using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
            {
                System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                cm.Matrix33 = a;
                ia.SetColorMatrix(cm);
                g.DrawImage(bubbleBmp, new Rectangle(x, y, bubbleBmp.Width, bubbleBmp.Height), 0, 0, bubbleBmp.Width, bubbleBmp.Height, GraphicsUnit.Pixel, ia);
            }
        }

        void OnBubbleMouseDown(object sender, MouseEventArgs e)
        {
            DateTime now = DateTime.Now;
            if (bubbleIsBreak) breakSnooze = now.AddMinutes(15); // "oke, nanti" -> diingetin lagi 15 menit
            if (bubbleEnd > now.AddSeconds(0.4)) bubbleEnd = now.AddSeconds(0.4);
        }

        void RenderBubble(DateTime now)
        {
            bool on = now < bubbleEnd;
            if (on && bubbleBmp == null) bubbleBmp = BuildBubble(); // dipakai juga oleh jendela OBS
            if (!on || !Visible)
            {
                if (bubbleWin.Visible) bubbleWin.Hide();
                return;
            }
            float a = BubbleAlpha(now);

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
            const float pad = 10, iconW = 24, tail = 10;
            float maxText = bubbleIsChat ? 230 : 200; // chat stream: huruf lebih besar biar kebaca penonton
            bool hasIcon = bubbleIcon.Length > 0, dots = typingPhase >= 0;
            using (Font f = new Font("Segoe UI", bubbleIsChat ? 15f : 13f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                SizeF ts;
                if (dots) ts = new SizeF(40, 20);
                else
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
                    if (dots) // tiga titik "lagi ngetik", satu titik naik bergantian
                        for (int i = 0; i < 3; i++)
                            using (SolidBrush db = new SolidBrush(Palette.C(i == typingPhase ? 0x2B2B2B : 0xA8A8A8)))
                                g.FillEllipse(db, tx + 4 + i * 12, pad + inner / 2 - 4 - (i == typingPhase ? 3 : 0), 8, 8);
                    else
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
            if (Visible) Present(canvas, Left, Top);
            if (obsWin != null && obsWin.Visible) obsWin.Invalidate();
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
                    // (ujung telinga jangan di atas y=14, nanti terpotong kanvas)
                    PointF[] le = { P(78, 62 + hy), P(86, 14 + hy), P(120, 40 + hy) };
                    PointF[] re = { P(182, 62 + hy), P(174, 14 + hy), P(140, 40 + hy) };
                    PointF[] le2 = { P(88, 52 + hy), P(91, 27 + hy), P(110, 42 + hy) };
                    PointF[] re2 = { P(172, 52 + hy), P(169, 27 + hy), P(150, 42 + hy) };
                    using (SolidBrush body = new SolidBrush(pal.Body))
                    using (SolidBrush inner = new SolidBrush(pal.InnerEar))
                    {
                        g.FillPolygon(body, le); g.DrawPolygon(ol, le);
                        g.FillPolygon(body, re); g.DrawPolygon(ol, re);
                        g.FillPolygon(inner, le2); g.FillPolygon(inner, re2);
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
                else if (f.ReadingGlasses) DrawReadingGlasses(g, hy);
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

                // kumis per hewan: kucing panjang, hamster pendek & tipis dekat hidung
                float wx = pal.Kind == 1 ? 112 : 98;   // pangkal (sisi kiri)
                float wl = pal.Kind == 1 ? 18 : 34;     // panjang
                using (Pen w = RoundPen(Color.FromArgb(pal.Kind == 1 ? 120 : 170, pal.Outline), pal.Kind == 1 ? 1.1f : 1.6f))
                {
                    g.DrawLine(w, wx, 96 + hy, wx - wl, 91 + hy);
                    g.DrawLine(w, wx, 101 + hy, wx - wl, 104 + hy);
                    g.DrawLine(w, 260 - wx, 96 + hy, 260 - wx + wl, 91 + hy);
                    g.DrawLine(w, 260 - wx, 101 + hy, 260 - wx + wl, 104 + hy);
                }

                g.Restore(turn);

                if (f.Headphones)
                {
                    Color cup = f.CallMic ? Palette.C(0x4EA8DE) : Palette.C(0xFF5A7A);
                    using (Pen band = RoundPen(Palette.C(0x2D2D35), 7f)) g.DrawArc(band, 66, 22 + hy, 128, 100, 195, 150);
                    using (GraphicsPath l = RoundRect(57, 62 + hy, 18, 32, 7)) FillDrawPath(g, l, cup, Palette.C(0x2D2D35), 2.5f);
                    using (GraphicsPath r = RoundRect(185, 62 + hy, 18, 32, 7)) FillDrawPath(g, r, cup, Palette.C(0x2D2D35), 2.5f);
                    if (f.CallMic)
                    {
                        using (Pen boom = RoundPen(Palette.C(0x2D2D35), 3f))
                            g.DrawBezier(boom, 66, 86 + hy, 68, 104 + hy, 92, 106 + hy, 114, 103 + hy);
                        using (GraphicsPath mic = RoundRect(108, 99 + hy, 11, 7, 3.5f))
                            FillDrawPath(g, mic, Palette.C(0x3A3F4B), Palette.C(0x1E2028), 1.5f);
                    }
                }

                if (f.Headband) DrawHeadband(g, hy);
                if (f.PartyHat) DrawPartyHat(g, hy); // ultah / tahun baru: topi pesta menggantikan topi tidur
                else if (f.SantaHat) DrawCap(g, hy, 0xE63946, 0x7A1E24, -1, 0xFFFFFF, 0xFFFFFF);
                else if (f.Peci) DrawPeci(g, hy);
                else if (f.NightCap) DrawNightCap(g, hy);
                else if (f.Beret) DrawBeret(g, hy);
                if (cfg.AksSemanggi) DrawClover(g, pal.Kind == 1 ? 175 : 165, (pal.Kind == 1 ? 32 : 38) + hy);
            }
        }

        // aksesori khas: semanggi berdaun empat terselip di telinga kanan (4 daun hati terpisah, bentuk X)
        void DrawClover(Graphics g, float x, float y)
        {
            using (Pen stem = RoundPen(Palette.C(0x2E7D32), 2f)) g.DrawBezier(stem, x, y, x - 1, y + 4, x - 3.5f, y + 7, x - 6, y + 8);
            GraphicsState s = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(0.7f, 0.7f); // kecil saja
            using (SolidBrush leaf = new SolidBrush(Palette.C(0x6CCB5F)))
            using (Pen ol = RoundPen(Palette.C(0x2E7D32), 1.4f))
            using (Pen vein = RoundPen(Palette.C(0xA8E39C), 1.1f))
                for (int i = 0; i < 4; i++)
                {
                    GraphicsState r = g.Save();
                    g.RotateTransform(45 + i * 90);
                    g.TranslateTransform(0, -1.2f); // celah kecil antar daun
                    using (GraphicsPath h = new GraphicsPath()) // daun hati: ujung lancip di tengah, dua lengkung di luar
                    {
                        h.AddBezier(0, 0, -6.5f, -2.5f, -7.5f, -9.5f, -3.6f, -10f);
                        h.AddBezier(-3.6f, -10f, -1.6f, -10.2f, -0.4f, -9f, 0, -7.6f);
                        h.AddBezier(0, -7.6f, 0.4f, -9f, 1.6f, -10.2f, 3.6f, -10f);
                        h.AddBezier(3.6f, -10f, 7.5f, -9.5f, 6.5f, -2.5f, 0, 0);
                        h.CloseFigure();
                        g.FillPath(leaf, h); g.DrawPath(ol, h);
                    }
                    g.DrawLine(vein, 0, -1.5f, 0, -6.5f);
                    g.Restore(r);
                }
            g.Restore(s);
        }

        // ikat kepala merah putih (17 Agustus): melingkar di dahi + simpul berkibar di kanan
        void DrawHeadband(Graphics g, float hy)
        {
            GraphicsState s = g.Save();
            using (GraphicsPath head = new GraphicsPath())
            {
                head.AddEllipse(70, 30 + hy, 120, 96);
                g.SetClip(head);
                using (SolidBrush r = new SolidBrush(Palette.C(0xE5262E))) g.FillRectangle(r, 60, 40 + hy, 140, 7);
                using (SolidBrush w = new SolidBrush(Palette.C(0xFFFFFF))) g.FillRectangle(w, 60, 47 + hy, 140, 6);
                using (Pen ln = new Pen(Color.FromArgb(90, 0, 0, 0), 1f)) { g.DrawLine(ln, 60, 40 + hy, 200, 40 + hy); g.DrawLine(ln, 60, 53 + hy, 200, 53 + hy); }
            }
            g.Restore(s);
            float wv = (float)Math.Sin(cheerT * 6) * 2f;
            for (int i = 0; i < 2; i++)
            {
                float dy = i * 7;
                using (GraphicsPath tail = new GraphicsPath())
                {
                    tail.AddPolygon(new PointF[] { P(182, 44 + dy + hy), P(200, 40 + dy * 1.6f + wv + hy), P(198, 47 + dy * 1.6f + wv + hy), P(182, 50 + dy + hy) });
                    FillDrawPath(g, tail, Palette.C(i == 0 ? 0xE5262E : 0xFFFFFF), Palette.C(0x8A1A1E), 1.4f);
                }
            }
        }

        // peci hitam (Lebaran)
        void DrawPeci(Graphics g, float hy)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(102, 44 + hy, 101, 34 + hy, 103, 26 + hy, 108, 24 + hy);
                p.AddLine(108, 24 + hy, 152, 24 + hy);
                p.AddBezier(152, 24 + hy, 157, 26 + hy, 159, 34 + hy, 158, 44 + hy);
                p.AddBezier(158, 44 + hy, 140, 40 + hy, 120, 40 + hy, 102, 44 + hy);
                FillDrawPath(g, p, Palette.C(0x23232B), Palette.C(0x0E0E12), 2.2f);
            }
            using (Pen hl = RoundPen(Color.FromArgb(70, 255, 255, 255), 2f)) g.DrawLine(hl, 110, 28 + hy, 150, 28 + hy);
            using (Pen gold = RoundPen(Palette.C(0xC9A227), 1.6f)) g.DrawBezier(gold, 103, 39 + hy, 120, 35 + hy, 140, 35 + hy, 157, 39 + hy);
        }

        // papan scene dipegang dua tangan di depan meja (menggantikan keyboard / laptop / dll.)
        void DrawSceneBoard(Graphics g, DateTime now, float t, bool cat, PointF ls, PointF rs)
        {
            float bob = scene == 2 ? 0f : (float)Math.Sin(t * 2.5) * 1.5f;
            float x = 58, y = 105 + bob, w = 144, h = 47; // bersandar di meja, tidak menutupi mulut
            PointF lp = P(x + 14, y + 3), rp = P(x + w - 14, y + 3);
            if (scene == 3) rp = P(206 + (float)Math.Sin(t * 10) * 8f, 64); // ending: satu tangan melambai
            if (cat) { DrawArm(g, ls, lp); DrawArm(g, rs, rp); }
            using (GraphicsPath fr = RoundRect(x, y, w, h, 8)) FillDrawPath(g, fr, Palette.C(0xA8744D), Palette.C(0x4E3220), 2.5f);
            using (GraphicsPath pp = RoundRect(x + 5, y + 5, w - 10, h - 10, 5)) FillDrawPath(g, pp, Palette.C(0xFFF8E7), Palette.C(0xC9A57A), 1.2f);
            string title = scene == 1 ? cfg.PapanMulai : scene == 2 ? "BRB · " + cfg.BrbKet : cfg.PapanEnding;
            Color tc = Palette.C(scene == 1 ? 0xE76F51 : scene == 2 ? 0x5B7FDB : 0xFF5C8A);
            DrawFitText(g, title, x + 9, y + 5, w - 18, 16, 12.5f, Palette.C(0x4E3220));
            string tm = SceneTimer(now, t);
            bool big = tm.Length <= 6;
            DrawFitText(g, tm, x + 9, y + 20, w - 18, 22, big ? 19f : 13f, tc);
            if (cat) { DrawPaw(g, lp, true, false); DrawPaw(g, rp, true, false); }
        }

        // badge merah "● LIVE 01:23:45" di depan meja (titik putih berkedip)
        float DrawLiveBadge(Graphics g, bool left) // left = mepet kiri (berbagi tempat dengan label lagu); hasil: tepi kanan badge
        {
            DateTime now = DateTime.Now;
            string txt = "LIVE  " + LiveText(now);
            using (Font f = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                float tw = g.MeasureString(txt, f).Width, w = tw + 26, h = 22, x = left ? 12 : 130 - w / 2, y = 166;
                using (GraphicsPath p = RoundRect(x, y, w, h, 11)) FillDrawPath(g, p, Palette.C(0xE63946), Palette.C(0x7A1C24), 2f);
                if (now.Millisecond < 650) using (SolidBrush d = new SolidBrush(Color.White)) g.FillEllipse(d, x + 8, y + 7, 8, 8);
                using (SolidBrush b = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(txt, f, b, new RectangleF(x + 18, y, tw + 4, h), sf);
                }
                return x + w;
            }
        }

        // label lagu Spotify di depan meja: ikon not hijau + judul yang berjalan kalau kepanjangan
        void DrawSongTag(Graphics g, float x0, float x1)
        {
            DateTime now = DateTime.Now;
            float y = 166, h = 22;
            bool fresh = (now - songNew).TotalSeconds < 1.5; // lagu baru: tepi hijau menyala sebentar
            using (GraphicsPath p = RoundRect(x0, y, x1 - x0, h, 11))
                FillDrawPath(g, p, Palette.C(0x1F2430), fresh ? Palette.C(0x1DB954) : Palette.C(0x0E1117), fresh ? 2.6f : 2f);
            using (SolidBrush gb = new SolidBrush(Palette.C(0x1DB954))) // not balok kecil
            {
                float nx = x0 + 9, ny = y + 5;
                g.FillEllipse(gb, nx, ny + 8, 5.5f, 4.5f);
                g.FillEllipse(gb, nx + 7, ny + 6.5f, 5.5f, 4.5f);
                g.FillRectangle(gb, nx + 4, ny, 1.6f, 10.5f);
                g.FillRectangle(gb, nx + 11, ny - 1.5f, 1.6f, 10.5f);
                g.FillPolygon(gb, new[] { P(nx + 4, ny), P(nx + 12.6f, ny - 1.5f), P(nx + 12.6f, ny + 1.5f), P(nx + 4, ny + 3) });
            }
            RectangleF box = new RectangleF(x0 + 25, y, x1 - x0 - 33, h);
            using (Font f = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.LineAlignment = StringAlignment.Center;
                float tw = g.MeasureString(songTitle, f).Width;
                songScroll = tw > box.Width;
                GraphicsState st = g.Save();
                g.SetClip(box, CombineMode.Intersect);
                if (tw <= box.Width) g.DrawString(songTitle, f, b, new RectangleF(box.X, box.Y, box.Width + 4, h), sf);
                else
                {
                    float gap = 40, off = (Environment.TickCount / 1000f * 28f) % (tw + gap); // jalan ke kiri, 28 px/detik
                    g.DrawString(songTitle, f, b, new RectangleF(box.X - off, box.Y, tw + 4, h), sf);
                    g.DrawString(songTitle, f, b, new RectangleF(box.X - off + tw + gap, box.Y, tw + 4, h), sf);
                }
                g.Restore(st);
            }
        }

        // tulisan di tengah kotak, ukuran huruf mengecil sendiri kalau kepanjangan
        static void DrawFitText(Graphics g, string s, float x, float y, float w, float h, float size, Color c)
        {
            if (string.IsNullOrEmpty(s)) return;
            for (; ; size -= 0.5f)
                using (Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    if (size > 7.5f && g.MeasureString(s, f).Width > w) continue;
                    using (SolidBrush b = new SolidBrush(c))
                    using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                    {
                        sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(s, f, b, new RectangleF(x, y, w, h), sf);
                    }
                    return;
                }
        }

        // efek emote: "prok prok!", "!?", "HAHAHA", air mata, "GG!"
        void DrawEmote(Graphics g, int k, float ep, float t, float hy)
        {
            int a = (int)(255 * Math.Max(0f, Math.Min(1f, Math.Min(ep * 6f, (1 - ep) * 4f))));
            switch (k)
            {
                case 1:
                    Glyph(g, "prok prok!", 15, Color.FromArgb(a, 0xF4, 0xA3, 0x00), 92, 2 + hy - ep * 6);
                    if (Math.Abs(Math.Sin(t * 18)) < 0.35) // garis kecil tiap tangan bertemu
                        using (Pen p = RoundPen(Color.FromArgb(a, 0xFF, 0xC8, 0x3D), 2f))
                        {
                            g.DrawLine(p, 130, 92, 130, 84); g.DrawLine(p, 121, 94, 115, 88); g.DrawLine(p, 139, 94, 145, 88);
                        }
                    break;
                case 2:
                    Glyph(g, "!?", 28, Color.FromArgb(a, 0xFF, 0x5A, 0x5A), 186, 2 + hy);
                    using (SolidBrush sw = new SolidBrush(Color.FromArgb(a * 220 / 255, 120, 200, 255)))
                        g.FillEllipse(sw, 70, 50 + hy + ep * 10, 7, 10);
                    break;
                case 6: // kaget sama suara: "!!", bulu berdiri, keringat, teriak kecil
                    {
                        float shake = (float)Math.Sin(t * 50) * 1.5f * (1 - ep);
                        Glyph(g, "!!", 30, Color.FromArgb(a, 0xFF, 0x3B, 0x3B), 190 + shake, 6);
                        Glyph(g, startleWord, 15, Color.FromArgb(a, 0xF4, 0x6A, 0x00), 6 + shake, Math.Max(4f, 18 + hy - ep * 6));
                        using (Pen fur = RoundPen(Color.FromArgb(a, pal.Outline), 3f))           // bulu berdiri di sekeliling kepala
                        using (Pen zap = RoundPen(Color.FromArgb(a * 3 / 4, 0xFF, 0x5A, 0x5A), 2.2f)) // garis kejut
                            for (int i = 0; i < 9; i++)
                            {
                                double ang = (-190 + i * 25) * Math.PI / 180;
                                float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang), cy = 78 + hy;
                                float r1 = 1.0f + (i % 2) * 0.1f;
                                g.DrawLines(fur, new[] { P(130 + cs * 58 - sn * 4, cy + sn * 46 + cs * 4), P(130 + cs * 70 * r1, cy + sn * 58 * r1), P(130 + cs * 58 + sn * 4, cy + sn * 46 - cs * 4) });
                                if (i % 2 == 0) g.DrawLine(zap, 130 + cs * 80, cy + sn * 66, 130 + cs * 90, cy + sn * 75);
                            }
                        using (SolidBrush sw = new SolidBrush(Color.FromArgb(a * 220 / 255, 120, 200, 255))) // keringat dingin
                        {
                            g.FillEllipse(sw, 68, 52 + hy + ep * 12, 7, 10);
                            g.FillEllipse(sw, 186, 60 + hy + ep * 9, 6, 9);
                        }
                    }
                    break;
                case 3:
                    {
                        int[] cols = { 0xFF5C8A, 0xF4A300, 0x3A86FF };
                        string ha = "HAHAHA";
                        for (int i = 0; i < ha.Length; i++)
                            Glyph(g, ha[i].ToString(), 15, Color.FromArgb(a, Palette.C(cols[i % 3])), 70 + i * 20,
                                  6 + hy - ep * 10 - (float)Math.Abs(Math.Sin(t * 10 + i)) * 5f);
                        using (SolidBrush tear = new SolidBrush(Color.FromArgb(a * 200 / 255, 120, 200, 255))) // air mata bahagia
                        {
                            g.FillEllipse(tear, 92, 78 + hy, 6, 8);
                            g.FillEllipse(tear, 162, 78 + hy, 6, 8);
                        }
                    }
                    break;
                case 4:
                    {
                        Color tc = Color.FromArgb(a * 215 / 255, 80, 165, 240), th = Color.FromArgb(a * 150 / 255, 255, 255, 255);
                        // genangan air mata di meja, makin lama makin lebar
                        float pw = 14 + Math.Min(1f, ep * 2f) * 22;
                        using (SolidBrush pd = new SolidBrush(Color.FromArgb(a * 170 / 255, 80, 165, 240)))
                        {
                            g.FillEllipse(pd, 96 - pw / 2, 146, pw, 7);
                            g.FillEllipse(pd, 164 - pw / 2, 146, pw, 7);
                        }
                        // sungai air mata: pita bergelombang dari mata turun ke dagu
                        foreach (float ex in new[] { 108f, 152f })
                        {
                            float dirx = ex < 130 ? -1 : 1;
                            PointF[] l = new PointF[7], r = new PointF[7];
                            for (int i = 0; i < 7; i++)
                            {
                                float yy = 84 + hy + i * 7f, wob = (float)Math.Sin(t * 14 - i * 0.9) * 1.6f;
                                float cx = ex + dirx * (i * 1.6f) + wob, w = 3.2f + i * 0.35f;
                                l[i] = P(cx - w, yy); r[6 - i] = P(cx + w, yy);
                            }
                            using (GraphicsPath river = new GraphicsPath())
                            {
                                river.AddCurve(l);
                                river.AddCurve(r);
                                river.CloseFigure();
                                using (SolidBrush b = new SolidBrush(tc)) g.FillPath(b, river);
                            }
                            using (Pen hl = RoundPen(th, 1.4f)) g.DrawLine(hl, ex + dirx * 2 - 1.5f, 88 + hy, ex + dirx * 6 - 1.5f, 110 + hy);
                            // tetesan muncrat ke samping (ala anime)
                            using (SolidBrush b = new SolidBrush(tc))
                                for (int i = 0; i < 3; i++)
                                {
                                    float ph = (t * 1.8f + i / 3f) % 1f;
                                    float dx = ex + dirx * (8 + ph * 34), dy = 80 + hy - (float)Math.Sin(ph * Math.PI) * 16 + ph * 22;
                                    g.FillEllipse(b, dx - 3, dy - 3, 6, 7);
                                }
                            // tetesan jatuh dari dagu ke meja
                            using (SolidBrush b = new SolidBrush(tc))
                            {
                                float ph = (t * 2.2f + (ex < 130 ? 0 : 0.5f)) % 1f;
                                g.FillEllipse(b, ex + dirx * 10 - 2.5f, 128 + hy + ph * (146 - 128 - hy), 5, 7);
                            }
                        }
                        using (Pen brow = RoundPen(pal.Outline, 3f)) // alis sedih: ujung dalam naik
                        {
                            g.DrawLine(brow, 96, 69 + hy, 115, 60 + hy);
                            g.DrawLine(brow, 164, 69 + hy, 145, 60 + hy);
                        }
                        // "HUWAAA" bergetar
                        string hw = "HUWAAA";
                        for (int i = 0; i < hw.Length; i++)
                            Glyph(g, hw[i].ToString(), 15 + (i > 2 ? 2 : 0), Color.FromArgb(a, 0x3A, 0x7B, 0xD5),
                                  176 + i * 12 + (float)Math.Sin(t * 40 + i) * 1.2f, 22 + hy + (float)Math.Sin(t * 36 + i * 2) * 1.5f - i * 1.5f);
                        Glyph(g, "hiks", 11, Color.FromArgb(a * 200 / 255, 0x5B, 0x7F, 0xDB), 52, 40 + hy - ep * 8);
                    }
                    break;
                case 5:
                    {
                        float s = 1f + (float)Math.Abs(Math.Sin(t * 8)) * 0.15f;
                        GraphicsState st = g.Save(); // "GG!" di pojok kanan atas, berdenyut, garis tepi gelap biar kebaca
                        g.TranslateTransform(214, 22);
                        g.ScaleTransform(s, s);
                        using (GraphicsPath gp = new GraphicsPath())
                        using (FontFamily ff = new FontFamily("Segoe UI"))
                        {
                            gp.AddString("GG!", ff, (int)FontStyle.Bold, 30, new PointF(-28, -20), StringFormat.GenericDefault);
                            using (Pen o = new Pen(Color.FromArgb(a, 0x9A, 0x6B, 0x00), 4f) { LineJoin = LineJoin.Round }) g.DrawPath(o, gp);
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(a, 0xFF, 0xD4, 0x3B))) g.FillPath(b, gp);
                        }
                        g.Restore(st);
                        Glyph(g, "✦", 14, Color.FromArgb(a, 0xFF, 0x5C, 0x8A), 184, 0);
                        Glyph(g, "✦", 12, Color.FromArgb(a, 0x5B, 0xC0, 0xEB), 240, 38);
                    }
                    break;
            }
        }

        // ---------------- gambar momen ----------------
        // petir / setrum: zig-zag kuning
        static void DrawBolt(Graphics g, float x, float y, float s, Color c)
        {
            PointF[] p = { P(x + 4 * s, y), P(x - 5 * s, y + 11 * s), P(x, y + 11 * s), P(x - 4 * s, y + 21 * s), P(x + 7 * s, y + 8 * s), P(x + 1.5f * s, y + 8 * s), P(x + 6 * s, y) };
            using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, p);
            using (Pen o = RoundPen(Color.FromArgb(c.A, 0x9A, 0x6B, 0x00), 1.4f)) g.DrawPolygon(o, p);
        }

        // kerupuk lomba 17-an: tergantung tali, bergoyang, makin habis digigit
        void DrawKerupuk(Graphics g, float t, float hy, int bites)
        {
            float sw = (float)Math.Sin(t * 2.2) * 4f, cx = 130 + sw, cy = 122 + hy;
            using (Pen rope = RoundPen(Color.FromArgb(200, 0x8A, 0x6A, 0x40), 1.2f)) g.DrawLine(rope, 130 + sw * 0.2f, 0, cx, cy - 13);
            GraphicsState s = g.Save();
            for (int i = 0; i < bites; i++) // bekas gigitan di bagian atas
            {
                double a = (-90 + (i - (bites - 1) / 2f) * 34) * Math.PI / 180;
                using (GraphicsPath b = new GraphicsPath())
                {
                    b.AddEllipse(cx + (float)Math.Cos(a) * 13 - 6, cy + (float)Math.Sin(a) * 13 - 6, 12, 12);
                    g.SetClip(b, CombineMode.Exclude);
                }
            }
            using (GraphicsPath k = new GraphicsPath())
            {
                PointF[] pts = new PointF[16];
                for (int i = 0; i < 16; i++) // tepi bergelombang
                {
                    double a = i * Math.PI * 2 / 16;
                    float r = i % 2 == 0 ? 13.5f : 12f;
                    pts[i] = P(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
                }
                k.AddClosedCurve(pts, 0.4f);
                FillDrawPath(g, k, Palette.C(0xF8EBC0), Palette.C(0xC9A65A), 1.6f);
            }
            using (SolidBrush d = new SolidBrush(Palette.C(0xD9B970)))
                for (int i = 0; i < 6; i++) g.FillEllipse(d, cx - 7 + (i * 5 % 13), cy - 5 + (i * 7 % 11), 2.2f, 2.2f);
            g.Restore(s);
        }

        // barang khas momen di meja kiri (menggantikan kopi pagi). false = tidak ada.
        bool DrawMomenProp(Graphics g, float t, Momen mo, string phase)
        {
            switch (mo)
            {
                case Momen.TahunBaru: DrawTrumpet(g, t); return true;
                case Momen.Lebaran: DrawKetupat(g, 22, 128, 1f); DrawKetupat(g, 44, 136, 0.75f); return true;
                case Momen.Agustusan: DrawFlag(g, t); return true;
                case Momen.Natal: DrawTree(g, t); return true;
                case Momen.Ramadan:
                    if (phase == "sahur") { DrawRicePlate(g, t); return true; }
                    if (phase == "ngabuburit") { DrawDeskClock(g, t); return true; }
                    if (phase == "buka") { DrawIftar(g); return true; }
                    return false;
            }
            return false;
        }

        void DrawTrumpet(Graphics g, float t)
        {
            using (GraphicsPath c = new GraphicsPath())
            {
                c.AddPolygon(new PointF[] { P(14, 132), P(14, 150), P(52, 143), P(52, 140) });
                FillDrawPath(g, c, Palette.C(0xFFC83D), Palette.C(0x9A6B00), 2f);
                GraphicsState s = g.Save();
                g.SetClip(c);
                using (Pen st = new Pen(Palette.C(0xFF5C8A), 3.5f))
                    for (int i = 0; i < 4; i++) g.DrawLine(st, 18 + i * 9, 128, 24 + i * 9, 152);
                g.Restore(s);
                using (Pen ol = RoundPen(Palette.C(0x9A6B00), 2f)) g.DrawPath(ol, c);
            }
            int[] cols = { 0x5BC0EB, 0x9BE564, 0xB28DFF, 0xFF5C8A };
            for (int i = 0; i < 4; i++) // rumbai di ujung lebar
                using (Pen r = RoundPen(Palette.C(cols[i]), 2f))
                    g.DrawLine(r, 14, 134 + i * 4.5f, 7 - (float)Math.Sin(t * 8 + i) * 2f, 132 + i * 5.5f);
        }

        void DrawKetupat(Graphics g, float cx, float cy, float s)
        {
            float r = 12 * s;
            PointF[] d = { P(cx, cy - r), P(cx + r, cy), P(cx, cy + r), P(cx - r, cy) };
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(d);
                FillDrawPath(g, p, Palette.C(0x8BC34A), Palette.C(0x3E6B1F), 2f);
                GraphicsState st = g.Save();
                g.SetClip(p);
                using (Pen w = new Pen(Palette.C(0xC5E1A5), 2.4f * s))
                    for (int i = -2; i <= 2; i++)
                    {
                        g.DrawLine(w, cx - r + i * 7 * s, cy - r, cx + r + i * 7 * s, cy + r);
                        g.DrawLine(w, cx + r + i * 7 * s, cy - r, cx - r + i * 7 * s, cy + r);
                    }
                g.Restore(st);
                using (Pen ol = RoundPen(Palette.C(0x3E6B1F), 2f)) g.DrawPath(ol, p);
            }
            using (Pen tail = RoundPen(Palette.C(0x6A9B35), 2.2f * s)) // ujung janur
            {
                g.DrawLine(tail, cx, cy - r, cx - 4 * s, cy - r - 9 * s);
                g.DrawLine(tail, cx, cy - r, cx + 5 * s, cy - r - 8 * s);
            }
        }

        void DrawFlag(Graphics g, float t)
        {
            using (Pen pole = RoundPen(Palette.C(0x8A8F98), 2.5f)) g.DrawLine(pole, 22, 150, 22, 100);
            using (Pen o = RoundPen(Palette.C(0x6D6F75), 1.5f)) FillDrawEllipse(g, Palette.C(0xD9D9D9), o, 19, 96, 6, 6);
            float wv = (float)Math.Sin(t * 4) * 1.6f;
            using (GraphicsPath red = new GraphicsPath())
            using (GraphicsPath white = new GraphicsPath())
            {
                red.AddLine(23, 102, 23, 111);
                red.AddBezier(23, 111, 31, 111 - wv, 39, 111 + wv, 50, 111);
                red.AddLine(50, 111, 50, 102);
                red.AddBezier(50, 102, 39, 102 + wv, 31, 102 - wv, 23, 102);
                white.AddLine(23, 111, 23, 120);
                white.AddBezier(23, 120, 31, 120 - wv, 39, 120 + wv, 50, 120);
                white.AddLine(50, 120, 50, 111);
                white.AddBezier(50, 111, 39, 111 + wv, 31, 111 - wv, 23, 111);
                FillDrawPath(g, white, Palette.C(0xFFFFFF), Palette.C(0x9A9A9A), 1.4f);
                FillDrawPath(g, red, Palette.C(0xE5262E), Palette.C(0x8A1A1E), 1.4f);
            }
            using (GraphicsPath b = RoundRect(14, 144, 16, 7, 3)) FillDrawPath(g, b, Palette.C(0x8A8F98), Palette.C(0x5A5E66), 1.5f);
        }

        void DrawTree(Graphics g, float t)
        {
            using (GraphicsPath tr = RoundRect(27, 138, 8, 12, 2)) FillDrawPath(g, tr, Palette.C(0x8B5E3C), Palette.C(0x4E3220), 1.6f);
            for (int i = 0; i < 3; i++)
                using (GraphicsPath lay = new GraphicsPath())
                {
                    float top = 104 + i * 10, half = 10 + i * 4;
                    lay.AddPolygon(new PointF[] { P(31, top), P(31 + half, top + 18), P(31 - half, top + 18) });
                    FillDrawPath(g, lay, Palette.C(0x2A9D8F), Palette.C(0x1B5E55), 1.8f);
                }
            int[] cols = { 0xFF5C8A, 0xFFC83D, 0x5BC0EB };
            PointF[] lights = { P(27, 119), P(36, 124), P(24, 131), P(33, 135), P(41, 139), P(20, 141) };
            for (int i = 0; i < lights.Length; i++)
            {
                bool on = ((int)(t * 3) + i) % 3 != 0; // kelap-kelip
                using (SolidBrush l = new SolidBrush(Color.FromArgb(on ? 255 : 90, Palette.C(cols[i % 3]))))
                    g.FillEllipse(l, lights[i].X - 2.5f, lights[i].Y - 2.5f, 5, 5);
            }
            PointF[] star = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? 7f : 3f;
                star[i] = P(31 + (float)Math.Cos(a) * r, 101 + (float)Math.Sin(a) * r);
            }
            using (SolidBrush b = new SolidBrush(Palette.C(0xFFD43B))) g.FillPolygon(b, star);
            using (Pen o = RoundPen(Palette.C(0x9A6B00), 1.3f)) g.DrawPolygon(o, star);
        }

        // sahur: sepiring nasi + telur ceplok, masih berasap
        void DrawRicePlate(Graphics g, float t)
        {
            for (int i = 0; i < 2; i++)
            {
                float ph = (t * 0.6f + i * 0.5f) % 1f;
                int alpha = (int)(150 * Math.Sin(ph * Math.PI));
                float x = 26 + i * 10, y = 126 - ph * 16, sw = (float)Math.Sin(t * 3 + i) * 2.5f;
                using (Pen s = RoundPen(Color.FromArgb(alpha, 170, 170, 170), 2.2f))
                    g.DrawCurve(s, new PointF[] { P(x, y), P(x + sw, y - 5), P(x - sw, y - 10) });
            }
            using (Pen o = new Pen(Palette.C(0x9A9A9A), 1.5f)) FillDrawEllipse(g, Palette.C(0xF4F4F4), o, 8, 141, 48, 11);
            using (Pen o = new Pen(Palette.C(0xCFCFCF), 1.5f)) FillDrawEllipse(g, Palette.C(0xFFFFFF), o, 15, 128, 34, 20);
            using (Pen o = new Pen(Palette.C(0xE0D7C0), 1.2f)) FillDrawEllipse(g, Palette.C(0xFFFDF5), o, 30, 128, 20, 10);
            using (SolidBrush y = new SolidBrush(Palette.C(0xFFB703))) g.FillEllipse(y, 37, 130, 7, 6);
        }

        // ngabuburit: jam meja, jarum menit berputar menunggu maghrib
        void DrawDeskClock(Graphics g, float t)
        {
            using (Pen leg = RoundPen(Palette.C(0x7A2E1E), 2.5f)) { g.DrawLine(leg, 22, 143, 18, 150); g.DrawLine(leg, 42, 143, 46, 150); }
            using (Pen o = RoundPen(Palette.C(0x7A2E1E), 2.5f)) FillDrawEllipse(g, Palette.C(0xE76F51), o, 14, 117, 36, 32);
            using (Pen o = RoundPen(Palette.C(0x7A2E1E), 1.5f)) FillDrawEllipse(g, Palette.C(0xFFF8E7), o, 19, 121, 26, 24);
            using (Pen bell = RoundPen(Palette.C(0x7A2E1E), 2f))
            {
                FillDrawEllipse(g, Palette.C(0xFFC83D), bell, 12, 112, 10, 8);
                FillDrawEllipse(g, Palette.C(0xFFC83D), bell, 42, 112, 10, 8);
            }
            float cx = 32, cy = 133;
            double ma = t * 1.2; // jarum menit (dipercepat, biar kelihatan nunggu)
            using (Pen h = RoundPen(Palette.C(0x2B2B2B), 2.2f)) g.DrawLine(h, cx, cy, cx - 1, cy + 7); // jarum jam ke angka 6
            using (Pen m = RoundPen(Palette.C(0x2B2B2B), 1.5f)) g.DrawLine(m, cx, cy, cx + (float)Math.Sin(ma) * 9, cy - (float)Math.Cos(ma) * 9);
            using (SolidBrush d = new SolidBrush(Palette.C(0xE76F51))) g.FillEllipse(d, cx - 1.5f, cy - 1.5f, 3, 3);
        }

        // buka puasa: piring kurma + es teh
        void DrawIftar(Graphics g)
        {
            using (Pen o = new Pen(Palette.C(0x9A9A9A), 1.5f)) FillDrawEllipse(g, Palette.C(0xF4F4F4), o, 6, 143, 32, 9);
            using (Pen o = RoundPen(Palette.C(0x3E1F10), 1.3f))
            {
                FillDrawEllipse(g, Palette.C(0x7B3F1E), o, 10, 138, 12, 8);
                FillDrawEllipse(g, Palette.C(0x7B3F1E), o, 21, 139, 12, 8);
                FillDrawEllipse(g, Palette.C(0x8E4A22), o, 15, 134, 12, 8);
            }
            using (Pen straw = RoundPen(Palette.C(0x5BC0EB), 2.2f)) g.DrawLine(straw, 49, 124, 55, 110);
            using (GraphicsPath gl = RoundRect(38, 120, 18, 30, 3))
            {
                using (SolidBrush glass = new SolidBrush(Color.FromArgb(90, 220, 235, 245))) g.FillPath(glass, gl);
                using (SolidBrush tea = new SolidBrush(Color.FromArgb(225, 0xC8, 0x70, 0x2A))) g.FillRectangle(tea, 39.5f, 126, 15, 22.5f);
                using (SolidBrush ice = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
                {
                    g.FillRectangle(ice, 41, 127, 6, 6);
                    g.FillRectangle(ice, 47, 131, 6, 6);
                    g.FillRectangle(ice, 42, 136, 5, 5);
                }
                using (Pen o = RoundPen(Color.FromArgb(200, 120, 140, 155), 1.6f)) g.DrawPath(o, gl);
            }
        }

        // kembang api tahun baru di pojok atas
        void DrawFireworks(Graphics g, float t)
        {
            int[] cols = { 0xFF5C8A, 0xFFC83D, 0x5BC0EB, 0x9BE564, 0xB28DFF };
            for (int k = 0; k < 2; k++)
            {
                float cyc = t / 2.2f + k * 0.5f, ph = cyc % 1f;
                if (ph > 0.75f) continue;
                float p = ph / 0.75f, cx = k == 0 ? 34 : 224, cy = k == 0 ? 30 : 24, r = 4 + p * 20;
                Color c = Color.FromArgb((int)(255 * (1 - p)), Palette.C(cols[((int)cyc + k * 2) % cols.Length]));
                using (SolidBrush b = new SolidBrush(c))
                using (Pen tr = RoundPen(Color.FromArgb(c.A / 2, c), 1.5f))
                    for (int i = 0; i < 10; i++)
                    {
                        double a = i * Math.PI / 5 + k;
                        float x = cx + (float)Math.Cos(a) * r, y = cy + (float)Math.Sin(a) * r + p * p * 6;
                        g.DrawLine(tr, cx + (float)Math.Cos(a) * r * 0.55f, cy + (float)Math.Sin(a) * r * 0.55f, x, y);
                        g.FillEllipse(b, x - 2, y - 2, 4, 4);
                    }
            }
        }

        // baterai lemah: ikon baterai merah berkedip di samping kepala
        void DrawBattery(Graphics g, float x, float y, float t)
        {
            int a = 140 + (int)(115 * Math.Abs(Math.Sin(t * 3)));
            using (GraphicsPath b = RoundRect(x, y, 26, 13, 3))
                FillDrawPath(g, b, Color.FromArgb(a, 255, 255, 255), Color.FromArgb(a, 0x3A, 0x3A, 0x3A), 2f);
            using (SolidBrush n = new SolidBrush(Color.FromArgb(a, 0x3A, 0x3A, 0x3A))) g.FillRectangle(n, x + 26, y + 4, 3, 5);
            using (SolidBrush r = new SolidBrush(Color.FromArgb(a, 0xE5, 0x26, 0x2E))) g.FillRectangle(r, x + 3, y + 3, 5, 7);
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

        void DrawNightCap(Graphics g, float hy) { DrawCap(g, hy, 0x5B7FDB, 0x2B3F7A, 0xDCE6FF, 0xF4F6FB, 0xFFF5D6); }

        // topi kerucut lemas ke kanan (topi tidur / topi santa); stripe < 0 = polos
        void DrawCap(Graphics g, float hy, int fill, int outline, int stripe, int brimCol, int pom)
        {
            using (GraphicsPath cap = new GraphicsPath())
            {
                cap.AddBezier(94, 46 + hy, 110, 22 + hy, 150, 8 + hy, 196, 20 + hy);
                cap.AddBezier(196, 20 + hy, 180, 30 + hy, 168, 40 + hy, 166, 48 + hy);
                cap.AddBezier(166, 48 + hy, 140, 38 + hy, 116, 38 + hy, 94, 46 + hy);
                FillDrawPath(g, cap, Palette.C(fill), Palette.C(outline), 2.5f);
                if (stripe >= 0)
                {
                    GraphicsState s = g.Save();
                    g.SetClip(cap);
                    using (Pen st = new Pen(Palette.C(stripe), 5f))
                        for (int i = 0; i < 4; i++) g.DrawLine(st, 112 + i * 22, 50 + hy, 128 + i * 22, 6 + hy);
                    g.Restore(s);
                }
            }
            using (GraphicsPath brim = RoundRect(90, 40 + hy, 80, 12, 6))
                FillDrawPath(g, brim, Palette.C(brimCol), Palette.C(outline), 2.2f);
            using (Pen ol = RoundPen(Palette.C(outline), 2f))
                FillDrawEllipse(g, Palette.C(pom), ol, 190, 13 + hy, 15, 15);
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
                return;
            }
            if (state == 4) // kesal / meringis (> <)
            {
                using (Pen p = RoundPen(pal.Outline, 3f))
                {
                    if (cx < 130) g.DrawLines(p, new PointF[] { P(cx - 6, cy - 5), P(cx + 4, cy), P(cx - 6, cy + 5) });
                    else g.DrawLines(p, new PointF[] { P(cx + 6, cy - 5), P(cx - 4, cy), P(cx + 6, cy + 5) });
                }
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
            if (act == Act.Meeting && !sleeping && (now - lastSound).TotalSeconds < 2.5) hy += (float)Math.Sin(t * 4.5) * 1.8f; // manggut saat meeting ada suara
            if (act == Act.Baca && !sleeping && now < scrollAnimUntil)
                hy += (float)Math.Sin((scrollAnimUntil - now).TotalSeconds / 0.32 * Math.PI) * 2.2f; // anggukan kecil saat scroll baca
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
            bool annoyed = cat && !sleeping && !welcome && now < frustratedUntil;
            bool proud = cat && !sleeping && !welcome && !annoyed && now < proudUntil;
            bool copyPeek = cat && !sleeping && !welcome && !annoyed && !proud && now < copyPeekUntil;
            if (proud) hy -= (float)Math.Abs(Math.Sin((proudUntil - now).TotalSeconds * 10)) * 4.5f;
            else if (copyPeek) hy -= 3.0f;

            // momen & baterai
            Momen momen = GetMomen(now);
            string rphase = momen == Momen.Ramadan ? RamadanPhase(now) : null;
            bool lowBat = cat && !sleeping && !welcome && batLow;
            bool plugged = cat && !sleeping && now < plugUntil;
            if (plugged) hy -= (float)Math.Abs(Math.Sin((plugUntil - now).TotalSeconds * 9)) * 6f;
            else if (lowBat) hy += 5f; // lemas, kepala turun
            // lomba makan kerupuk (17 Agustus): tiap 3,2 dtk satu gigitan, 5 gigitan lalu kerupuk baru
            float kc = t % 16f;
            int bites = (int)(kc / 3.2f);
            bool biting = momen == Momen.Agustusan && cat && !sleeping && bites > 0 && kc % 3.2f < 0.45f;
            if (biting) hy -= 3f;
            // emote cepat
            float ep = (float)((now - emoteStart).TotalSeconds / EmoteDur);
            int emote = cat && !sleeping && ep >= 0 && ep < 1 ? emoteKind : 0;
            clapK = emote == 1 ? Math.Min(1f, Math.Min(ep, 1 - ep) * 8f) : 0f;
            if (emote == 2 || emote == 6) hy -= (float)Math.Sin(Math.Min(1f, ep * 4) * Math.PI) * (emote == 6 ? 16f : 12f); // kaget: loncat
            else if (emote == 3) hy -= (float)Math.Abs(Math.Sin(t * 14)) * 3f;           // ketawa: badan berguncang
            else if (emote == 4) hy += 3f + (float)Math.Abs(Math.Sin(t * 11)) * 2.5f;   // nangis: sesenggukan
            if (scene == 2 && cat && emote == 0) hy += BrbSholat ? 2f : 6f;          // BRB: kepala tertunduk (tidur / sholat)
            int aiPh = act == Act.AI && cat && scene == 0 ? AIPhase(now) : -1;
            int trk = trick > 0 && cat && scene == 0 && !sleeping ? trick : 0; // atraksi saat sepi
            bool nodSnap = false;
            if (trk == 5 && emote == 0) hy += NodDown(t, out nodSnap);
            if (aiPh == 2 && emote == 0) hy += (float)Math.Abs(Math.Sin(t * 3.2)) * 2.2f; // AI menjawab: manggut-manggut

            // siklus makan popcorn (0 = tangan di ember, 1 = di mulut)
            float eat = 0f;
            if (act == Act.Nonton)
            {
                float p = (t % 4.5f) / 4.5f;
                eat = p < 0.12f ? p / 0.12f : p < 0.32f ? 1f : p < 0.44f ? 1f - (p - 0.32f) / 0.12f : 0f;
            }

            GraphicsState leanSt = null;
            if (trk == 4) { leanSt = g.Save(); Lean(g, LeanK(TrickP(now))); } // halo penonton: condong ke kamera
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
                f.Headphones = music || act == Act.Meeting;
                f.CallMic = act == Act.Meeting;
                if (act == Act.Laptop) { f.Glasses = true; f.Glow = Color.FromArgb(38, 120, 180, 255); }
                if (act == Act.Meeting) { f.Glow = Color.FromArgb(24, 150, 210, 255); }
                if (act == Act.Desain) { f.Beret = true; f.Glow = Color.FromArgb(28, 255, 195, 130); }
                if (act == Act.Baca) { f.ReadingGlasses = true; f.Glow = Color.FromArgb(24, 255, 248, 220); }
                if (act == Act.AI)
                {
                    f.Glow = Color.FromArgb(30, 190, 150, 255);
                    if (aiPh == 1 || aiPh == 2) { f.LookX = -2.2f; f.Look = 0.4f; } // menatap robot
                    if (AITos(aiPh, t) || (aiPh == 2 && t % 7f >= 5f && t % 7f < 6.3f)) f.Eyes = 2;
                }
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
                ApplyMomen(f, now);
                if (lowBat) { f.Sleepy = true; f.Shades = false; }
                if (plugged) { f.Big = true; f.MouthO = true; }
                if (biting) { f.MouthO = true; f.Puff = 0; f.Munch = 0; }
                if (panic) { f.Big = true; f.Brows = true; f.MouthO = true; f.Puff = 0; f.Munch = 0; f.Shades = false; } // mata melotot harus kelihatan
                if (annoyed) { f.Eyes = 4; f.Brows = true; f.MouthO = true; f.Tongue = false; f.Puff = 0; f.Munch = 0; f.Shades = false; }
                else if (proud) { f.Eyes = 2; f.Tongue = false; f.Puff = 0; f.Munch = 0; }
                else if (copyPeek) { f.Big = true; f.MouthO = true; f.Puff = 0; f.Munch = 0; f.Shades = false; }
                if (welcome) { f.Eyes = 2; f.Yawn = 0.45f; f.Puff = 0; f.Munch = 0; f.MouthO = false; } // ^o^
                if (emote == 1) f.Eyes = 2;
                else if (emote == 2 || emote == 6) { f.Eyes = 0; f.Big = true; f.MouthO = true; f.Yawn = 0; f.Shades = false; }
                else if (emote == 3) { f.Eyes = 2; f.Yawn = 0.55f; f.MouthO = false; f.Puff = 0; f.Munch = 0; }
                else if (emote == 4) // nangis kejer: mata merem, mulut meraung (bergetar)
                {
                    f.Eyes = 1; f.Sleepy = false; f.Tongue = false; f.MouthO = false; f.Shades = false; f.Puff = 0; f.Munch = 0;
                    f.Yawn = 0.5f + (float)Math.Sin(t * 22) * 0.12f;
                }
                if (scene > 0) // papan scene: lepas aksesoris aktivitas
                {
                    f.Glasses = false; f.ReadingGlasses = false; f.Beret = false; f.Brows = false; f.Tongue = false; f.Glow = Color.Empty;
                    if (scene == 1) { f.Headphones = true; f.CallMic = true; }                         // starting soon: siap-siap pakai headset
                    else if (scene == 2) { f.Eyes = 1; f.Headphones = false; f.CallMic = false; f.Yawn = 0; f.MouthO = false; f.Big = false; f.Sleepy = false; if (BrbSholat) f.Peci = true; else f.NightCap = true; } // BRB: tidur, atau pakai peci kalau sholat
                    else if (emote == 0) f.Eyes = 2;                                                    // ending: ^ ^
                }
                if (trk > 0) // atraksi: lepas aksesoris aktivitas
                {
                    f.Glasses = false; f.ReadingGlasses = false; f.Beret = false; f.Brows = false; f.Tongue = false; f.Glow = Color.Empty; f.CallMic = false;
                    float tp = TrickP(now);
                    if (trk == 1) { f.Look = tp > 0.78f ? 1.5f : (float)Math.Abs(Math.Sin(t * 2.4)) * 2.5f; f.LookX = 1.2f; f.MouthO = tp > 0.78f; }
                    else if (trk == 2) { f.Look = -2.2f; f.LookX = (float)Math.Cos(t * 5.65) * 1.5f; if (tp > 0.85f) f.Eyes = 2; }
                    else if (trk == 3) { bool blow = t % 2f < 1.1f; f.MouthO = blow; if (blow) f.Puff = 3f; f.LookX = -1f; }
                    else if (trk == 4) { if (tp > 0.3f && tp < 0.8f) f.Eyes = 2; f.Look = 0; f.LookX = 0; }
                    else if (trk == 5) { f.Eyes = nodSnap ? 0 : 1; f.Big = nodSnap; f.Sleepy = false; f.Yawn = 0; }
                }
                GraphicsState hs = g.Save();
                if (annoyed) g.TranslateTransform((float)Math.Sin(t * 44) * 3.5f, 0);
                else if (emote == 3) g.TranslateTransform((float)Math.Sin(t * 30) * 2f, 0);
                DrawHead(g, hy, f);
                g.Restore(hs);
            }
            if (leanSt != null) g.Restore(leanSt);

            DrawDesk(g);
            if (act == Act.AI && scene == 0) DrawRobot(g, t, aiPh < 0 ? 3 : aiPh); // robot AI menggantikan barang di kiri meja
            else if (IsUltah(now)) DrawCake(g, t);                      // kue ulang tahun
            else if (!DrawMomenProp(g, t, momen, rphase) && IsPagi(clock) && momen != Momen.Ramadan) DrawMug(g, t); // kopi pagi (kecuali lagi puasa)
            if (act != Act.Nonton) DrawFish(g, IsSiang(clock) && momen != Momen.Ramadan); // camilan kecil; penuh saat makan siang (ikan / biji / beri)

            PointF ls = P(96, 128 - breathe), rs = P(164, 128 - breathe);
            float swipe = SwipeK(now);
            if (scene > 0) DrawSceneBoard(g, now, t, cat, ls, rs);
            else if (trk > 0) DrawTrick(g, now, t, hy, ls, rs);
            else switch (act)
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

                case Act.Meeting:
                    DrawNotepad(g, now, t);
                    if (cat)
                    {
                        bool writing = now < rightUntil || (t % 7f < 2.2f);
                        PointF lp = Lerp(P(98, 122 + (float)Math.Sin(t * 2.5) * 1.5f), P(102, 138), leftT);
                        PointF rp = writing ? P(138 + (float)Math.Sin(t * 9) * 9f, 135 + (float)Math.Cos(t * 18) * 2f) : P(146, 138);
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, stretch > 0, false);
                        DrawPaw(g, rp, stretch > 0, false);
                        if (stretch == 0) DrawPen(g, rp, Palette.C(0x3A86FF));
                    }
                    break;

                case Act.Desain:
                    DrawTablet(g, now, t);
                    if (cat)
                    {
                        PointF lp = P(83, 138 + leftT * 3f);
                        float sx = 138 + (float)Math.Cos(t * 3.2) * 12f, sy = 138 + (float)Math.Sin(t * 6.4) * 4f;
                        if (MouseActive(now))
                        {
                            Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
                            float nx = Math.Max(0f, Math.Min(1f, (lastMouse.X - wa.Left) / (float)Math.Max(1, wa.Width)));
                            float ny = Math.Max(0f, Math.Min(1f, (lastMouse.Y - wa.Top) / (float)Math.Max(1, wa.Height)));
                            sx = 108f + nx * 60f;
                            sy = 128f + ny * 18f;
                        }
                        PointF rp = P(sx, sy);
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, stretch > 0, false);
                        DrawPaw(g, rp, stretch > 0, false);
                        if (stretch == 0) DrawPen(g, rp, Palette.C(0xFF7B54));
                    }
                    break;

                case Act.Baca:
                    {
                        float flip = now < scrollAnimUntil ? 1f - (float)(scrollAnimUntil - now).TotalSeconds / 0.32f : 0f;
                        DrawBook(g, t, flip, scrollDir);
                        if (cat)
                        {
                            PointF lp = P(88, 141);
                            PointF rp = flip > 0f
                                ? Lerp(P(168, 138), P(118, 130), (float)Math.Sin(flip * Math.PI))
                                : P(160 + (float)Math.Sin(t * 1.6) * 5f, 141);
                            StretchPaws(stretch, ref lp, ref rp);
                            DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                            DrawPaw(g, lp, stretch > 0, false);
                            DrawPaw(g, rp, stretch > 0, false);
                        }
                    }
                    break;

                case Act.AI:
                    DrawKeyboard(g, now);
                    if (cat)
                    {
                        int ph = AIPhase(now);
                        PointF lp, rp;
                        if (ph == 0) // ngetik pertanyaan
                        {
                            lp = Lerp(P(90, 112), P(101, 142), leftT); rp = Lerp(P(170, 112), P(159, 142), rightT);
                            ApplySwipe(now, swipe, ls, rs, ref lp, ref rp);
                        }
                        else
                        {
                            float tapL = ph == 1 ? (float)Math.Abs(Math.Sin(t * 9)) * 4f : 0f; // nunggu: jari ketuk-ketuk
                            float tapR = ph == 1 ? (float)Math.Abs(Math.Sin(t * 9 + 1.6)) * 4f : 0f;
                            lp = P(98, 140 - tapL); rp = P(162, 140 - tapR);
                            if (AITos(ph, t)) lp = Lerp(lp, P(64, 102), (float)Math.Sin(Math.Min(1f, (t % 18f) / 1.4f) * Math.PI)); // tos!
                        }
                        StretchPaws(stretch, ref lp, ref rp);
                        DrawArm(g, ls, lp); DrawArm(g, rs, rp);
                        DrawPaw(g, lp, ph == 0 ? leftT < 0.5f || stretch > 0 : stretch > 0, ph == 0 && now < leftUntil);
                        DrawPaw(g, rp, ph == 0 ? rightT < 0.5f || stretch > 0 : stretch > 0, ph == 0 && now < rightUntil);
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

            if (sleeping || (scene == 2 && !BrbSholat)) DrawZzz(g, t, 184, 46);
            if (scene == 3) // ending: hati melayang dari dua sisi
                for (int i = 0; i < 4; i++)
                {
                    float ph = (t * 0.5f + i * 0.25f) % 1f;
                    Glyph(g, "♥", 13 + (i % 2) * 4, Color.FromArgb((int)(230 * Math.Sin(ph * Math.PI)), 0xFF, 0x5C, 0x8A),
                          (i % 2 == 0 ? 30 : 212) + (float)Math.Sin(t * 3 + i) * 6, 100 - ph * 90);
                }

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

            if (momen == Momen.Agustusan && !sleeping) DrawKerupuk(g, t, hy, bites); // di depan laptop / keyboard
            if (momen == Momen.TahunBaru) DrawFireworks(g, t);
            if (lowBat) DrawBattery(g, 186, 30 + hy, t);
            if (plugged)
            {
                float pk = Math.Min(1f, (float)(plugUntil - now).TotalSeconds);
                DrawBolt(g, 60, 34 + hy - (1 - pk) * 10, 1.1f, Color.FromArgb((int)(255 * pk), 0xFF, 0xC8, 0x3D));
                DrawBolt(g, 196, 28 + hy - (1 - pk) * 12, 1.3f, Color.FromArgb((int)(255 * pk), 0xFF, 0xC8, 0x3D));
            }
            if (aiPh == 2 && t % 7f >= 5f && t % 7f < 6.3f) DrawBulb(g, 194, 22 + hy, Math.Min(1f, (t % 7f - 5f) * 5f)); // "ooh!"
            if (petting) DrawHearts(g, now, 100, 40);
            if (welcome) DrawWelcome(g, wp, hy);
            if (emote > 0) DrawEmote(g, emote, ep, t, hy);
            if (panic) DrawPanic(g, t, hy);
            if (annoyed) DrawAngerMark(g, 184, 34 + hy, t);
            if (proud)
            {
                float pk = Math.Max(0f, Math.Min(1f, (float)(proudUntil - now).TotalSeconds / 1.2f));
                Color gc = Color.FromArgb((int)(255 * pk), 0xFF, 0xC8, 0x3D);
                Glyph(g, "✦", 15, gc, 72, 40 + hy - (1 - pk) * 14);
                Glyph(g, "✦", 18, gc, 178, 34 + hy - (1 - pk) * 18);
                Glyph(g, "✓", 15, Color.FromArgb((int)(255 * pk), 0x06, 0xD6, 0xA0), 188, 52 + hy - (1 - pk) * 12);
            }
            if (copyPeek && now >= alertUntil)
            {
                float ck = Math.Max(0f, Math.Min(1f, (float)(copyPeekUntil - now).TotalSeconds / 0.75f));
                Glyph(g, "!", 22, Color.FromArgb((int)(255 * ck), 0x4E, 0xA8, 0xDE), 184, 12 + hy);
            }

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
            if (clapK > 0f) // emote tepuk tangan: dua tangan bertemu di depan dada
            {
                float gap = (float)Math.Abs(Math.Sin(cheerT * 18)) * 16f;
                lp = Lerp(lp, P(120 - gap, 104), clapK);
                rp = Lerp(rp, P(140 + gap, 104), clapK);
            }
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

        // robot AI di kiri meja: layar wajah, antena, roda gigi saat mikir, balon "..." / baris teks saat menjawab
        void DrawRobot(Graphics g, float t, int ph)
        {
            Color ol = Palette.C(0x4B5A6B), metal = Palette.C(0xC9D6E3), light = Palette.C(0xE6EDF4), cyan = Palette.C(0x5CE1E6);
            bool tos = AITos(ph, t);
            float tk = tos ? (float)Math.Sin(Math.Min(1f, (t % 18f) / 1.4f) * Math.PI) : 0f;
            float bob = ph == 2 ? (float)Math.Abs(Math.Sin(t * 6)) * 1.2f : 0f;

            using (GraphicsPath w = RoundRect(15, 143, 38, 8, 4)) FillDrawPath(g, w, Palette.C(0x5B6573), Palette.C(0x2E3540), 1.8f); // roda
            using (Pen p = RoundPen(ol, 2.2f)) // tangan kiri (diam) & kanan (ke arah kucing; naik waktu tos)
            {
                g.DrawLine(p, 19, 122, 11, 134);
                PointF hand = Lerp(P(58, 134), P(62, 104), tk);
                g.DrawLine(p, 49, 122, hand.X, hand.Y);
                FillDrawEllipse(g, metal, p, 7, 132, 8, 8);
                FillDrawEllipse(g, metal, p, hand.X - 4, hand.Y - 4, 8, 8);
            }
            using (GraphicsPath b = RoundRect(18, 112 - bob, 32, 32, 7)) FillDrawPath(g, b, metal, ol, 2.2f); // badan
            bool blink = ph == 1 ? (t * 6) % 1f < 0.5f : (t % 2.4f) < 1.6f;
            using (SolidBrush l = new SolidBrush(blink ? Palette.C(ph == 1 ? 0xFFC83D : 0x52D17C) : Palette.C(0x7F8C99)))
                g.FillEllipse(l, 29, 122 - bob, 10, 10);
            using (Pen p = RoundPen(ol, 2.2f)) // antena
            {
                g.DrawLine(p, 34, 82 - bob, 34, 72 - bob);
                bool on = ph == 1 ? (t * 8) % 1f < 0.5f : ph == 2;
                FillDrawEllipse(g, on ? Palette.C(0xFF5C5C) : Palette.C(0xB9C2CC), p, 30, 66 - bob, 8, 8);
                if (on) using (SolidBrush gl = new SolidBrush(Color.FromArgb(70, 255, 92, 92))) g.FillEllipse(gl, 26, 62 - bob, 16, 16);
            }
            using (GraphicsPath h = RoundRect(12, 82 - bob, 44, 32, 9)) FillDrawPath(g, h, light, ol, 2.4f); // kepala
            using (GraphicsPath s = RoundRect(17, 87 - bob, 34, 22, 6)) FillDrawPath(g, s, Palette.C(0x1F2A3A), Palette.C(0x10161F), 1.5f); // layar

            float ex = ph == 0 || ph == 2 || tos ? 2.5f : 0f;   // menatap kucing (kanan)
            float ey = ph == 1 ? -3f : 0f;                      // mikir: mata melirik ke atas
            using (SolidBrush e = new SolidBrush(cyan))
            using (Pen ep = RoundPen(cyan, 2f))
            {
                if (tos || (ph == 3 && t % 5f < 0.9f))           // senang: ^ ^
                {
                    g.DrawLines(ep, new[] { P(22 + ex, 98 - bob), P(25 + ex, 95 - bob), P(28 + ex, 98 - bob) });
                    g.DrawLines(ep, new[] { P(36 + ex, 98 - bob), P(39 + ex, 95 - bob), P(42 + ex, 98 - bob) });
                }
                else if ((t % 3.1f) < 0.12f)                     // kedip
                {
                    g.DrawLine(ep, 22 + ex, 96 - bob, 28 + ex, 96 - bob);
                    g.DrawLine(ep, 36 + ex, 96 - bob, 42 + ex, 96 - bob);
                }
                else
                {
                    g.FillEllipse(e, 22 + ex, 92 + ey - bob, 6, 7);
                    g.FillEllipse(e, 36 + ex, 92 + ey - bob, 6, 7);
                }
                if (ph == 2) // menjawab: mulut gelombang bergerak
                {
                    PointF[] m = new PointF[6];
                    for (int i = 0; i < 6; i++) m[i] = P(24 + i * 4 + ex * 0.5f, 104 - bob + (float)Math.Sin(t * 16 + i * 1.3) * 1.8f);
                    g.DrawLines(ep, m);
                }
                else g.DrawLine(ep, 29 + ex * 0.5f, 104 - bob, 37 + ex * 0.5f, 104 - bob);
            }

            if (ph == 1) // roda gigi berputar + balon "..."
            {
                GraphicsState st = g.Save();
                g.TranslateTransform(60, 82); g.RotateTransform(t * 120f);
                using (SolidBrush gb = new SolidBrush(Palette.C(0x9AA6B2)))
                {
                    for (int i = 0; i < 6; i++) { g.FillRectangle(gb, -1.8f, -7.5f, 3.6f, 4f); g.RotateTransform(60); }
                    g.FillEllipse(gb, -5, -5, 10, 10);
                }
                using (SolidBrush hole = new SolidBrush(Palette.C(0x5B6573))) g.FillEllipse(hole, -1.8f, -1.8f, 3.6f, 3.6f);
                g.Restore(st);
                using (GraphicsPath bb = RoundRect(40, 50, 32, 17, 8)) FillDrawPath(g, bb, Color.White, Palette.C(0x9AA6B2), 1.6f);
                using (SolidBrush d = new SolidBrush(Palette.C(0x6B7785)))
                    for (int i = 0; i < 3; i++)
                    {
                        float up = (float)Math.Max(0, Math.Sin(t * 7 - i * 0.9)) * 2.5f;
                        g.FillEllipse(d, 47 + i * 7, 56 - up, 4.5f, 4.5f);
                    }
            }
            else if (ph == 2) // balon berisi baris teks yang bertambah
            {
                using (GraphicsPath bb = RoundRect(38, 46, 36, 24, 7)) FillDrawPath(g, bb, Color.White, Palette.C(0x9AA6B2), 1.6f);
                float grow = (t * 0.9f) % 1f;
                using (Pen ln = RoundPen(Palette.C(0x8C98A6), 2.2f))
                {
                    g.DrawLine(ln, 43, 53, 69, 53);
                    g.DrawLine(ln, 43, 58, 64, 58);
                    g.DrawLine(ln, 43, 63, 43 + 22 * grow, 63);
                }
            }
            if (tos && tk > 0.85f) // bintang kecil saat tangan bertemu
                using (Pen sp = RoundPen(Palette.C(0xFFC83D), 2f))
                    for (int i = 0; i < 4; i++)
                    {
                        double a = i * Math.PI / 2 + Math.PI / 4;
                        g.DrawLine(sp, 62 + (float)Math.Cos(a) * 6, 98 + (float)Math.Sin(a) * 6, 62 + (float)Math.Cos(a) * 11, 98 + (float)Math.Sin(a) * 11);
                    }
        }

        // bohlam ide di samping kepala ("ooh!")
        void DrawBulb(Graphics g, float x, float y, float a)
        {
            int al = (int)(255 * a);
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(al / 3, 255, 214, 80))) g.FillEllipse(glow, x - 12, y - 12, 24, 24);
            using (Pen o = RoundPen(Color.FromArgb(al, 0xB8, 0x86, 0x0B), 1.8f))
            {
                FillDrawEllipse(g, Color.FromArgb(al, 0xFF, 0xD6, 0x50), o, x - 7, y - 8, 14, 14);
                using (GraphicsPath b = RoundRect(x - 3.5f, y + 5, 7, 6, 1.5f)) FillDrawPath(g, b, Color.FromArgb(al, 0x9A, 0xA3, 0xAE), Color.FromArgb(al, 0x5B, 0x62, 0x70), 1.4f);
            }
            using (Pen r = RoundPen(Color.FromArgb(al, 0xFF, 0xC8, 0x3D), 1.8f))
                for (int i = 0; i < 5; i++)
                {
                    double ang = (-160 + i * 35) * Math.PI / 180;
                    g.DrawLine(r, x + (float)Math.Cos(ang) * 11, y + (float)Math.Sin(ang) * 11, x + (float)Math.Cos(ang) * 15, y + (float)Math.Sin(ang) * 15);
                }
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

        // bekal makan siang per hewan: kucing = ikan, hamster = biji bunga matahari
        void DrawFish(Graphics g, bool full)
        {
            using (Pen o = new Pen(Palette.C(0x9A9A9A), 1.5f)) FillDrawEllipse(g, Palette.C(0xF4F4F4), o, 198, 145, 54, 11);
            if (pal.Kind == 1) { DrawSeeds(g, full ? 7 : 3); return; }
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

            if (Live && SongShown) DrawSongTag(g, DrawLiveBadge(g, true) + 5, 248); // live + lagu: badge kiri, lagu kanan
            else if (Live) DrawLiveBadge(g, false); // timer live menggantikan penghitung ketukan
            else if (SongShown) DrawSongTag(g, 22, 238);
            else if (cfg.Counter)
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

        void DrawBeret(Graphics g, float hy)
        {
            GraphicsState s = g.Save();
            g.TranslateTransform(126, 33 + hy);
            g.RotateTransform(-11f);
            using (Pen ol = RoundPen(Palette.C(0x6E1B24), 2.5f))
            {
                using (Pen stem = RoundPen(Palette.C(0x6E1B24), 3f)) g.DrawLine(stem, 0, -12, 3, -17);
                FillDrawEllipse(g, Palette.C(0xD64550), ol, -36, -12, 72, 23);
            }
            using (GraphicsPath band = RoundRect(-29, 6, 58, 6, 3f))
                FillDrawPath(g, band, Palette.C(0x8C2330), Palette.C(0x52121A), 1.8f);
            g.Restore(s);
        }

        void DrawReadingGlasses(Graphics g, float hy)
        {
            using (Pen gp = RoundPen(Palette.C(0x7A4E24), 2.3f))
            using (SolidBrush lens = new SolidBrush(Color.FromArgb(45, 255, 248, 220)))
            {
                using (GraphicsPath l = RoundRect(96, 75 + hy, 24, 15, 5)) { g.FillPath(lens, l); g.DrawPath(gp, l); }
                using (GraphicsPath r = RoundRect(140, 75 + hy, 24, 15, 5)) { g.FillPath(lens, r); g.DrawPath(gp, r); }
                g.DrawLine(gp, 120, 80 + hy, 140, 80 + hy);
                g.DrawLine(gp, 96, 79 + hy, 76, 73 + hy);
                g.DrawLine(gp, 164, 79 + hy, 184, 73 + hy);
            }
        }

        void DrawAngerMark(Graphics g, float cx, float cy, float t)
        {
            float pulse = 1f + (float)Math.Sin(t * 20) * 0.12f;
            GraphicsState s = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(pulse, pulse);
            using (Pen p = RoundPen(Palette.C(0xFF4D6D), 2.6f))
            {
                g.DrawArc(p, -10, -10, 8, 8, 0, 90);
                g.DrawArc(p, 2, -10, 8, 8, 90, 90);
                g.DrawArc(p, 2, 2, 8, 8, 180, 90);
                g.DrawArc(p, -10, 2, 8, 8, 270, 90);
            }
            g.Restore(s);
        }

        void DrawPen(Graphics g, PointF paw, Color col)
        {
            using (Pen b = RoundPen(col, 4.2f)) g.DrawLine(b, paw.X - 3, paw.Y + 4, paw.X + 11, paw.Y - 19);
            using (Pen o = RoundPen(Palette.C(0x2B2D42), 1.6f)) g.DrawLine(o, paw.X + 11, paw.Y - 19, paw.X + 14, paw.Y - 23);
        }

        void DrawNotepad(Graphics g, DateTime now, float t)
        {
            // lampu "ON AIR" kecil di sudut kiri meja
            using (GraphicsPath cam = RoundRect(66, 134, 14, 16, 3))
                FillDrawPath(g, cam, Palette.C(0x3B3F46), Palette.C(0x1F2226), 1.8f);
            bool blink = ((int)(t * 2.5f)) % 2 == 0;
            using (SolidBrush led = new SolidBrush(Palette.C(blink ? 0xFF4D6D : 0x8C2330)))
                g.FillEllipse(led, 70, 139, 6, 6);

            using (GraphicsPath pad = RoundRect(92, 128, 78, 28, 4))
                FillDrawPath(g, pad, Palette.C(0xFFFDF7), Palette.C(0x5C677D), 2f);
            using (Pen sp = RoundPen(Palette.C(0x8D99AE), 2f))
                for (int i = 0; i < 6; i++) g.DrawArc(sp, 98 + i * 11, 124, 6, 8, 180, 180);
            using (Pen ln = RoundPen(Palette.C(0xA8C6FA), 1.2f))
                for (int i = 0; i < 3; i++) g.DrawLine(ln, 100, 137 + i * 6, 162, 137 + i * 6);
        }

        void DrawTablet(Graphics g, DateTime now, float t)
        {
            using (GraphicsPath tb = RoundRect(72, 124, 116, 32, 6))
                FillDrawPath(g, tb, Palette.C(0x2B2D42), Palette.C(0x14151F), 2.2f);
            using (GraphicsPath scr = RoundRect(92, 127, 90, 25, 3))
                FillDrawPath(g, scr, Palette.C(0xFFF9F0), Palette.C(0x4A4E69), 1.4f);
            int[] dots = { 0xFF5C8A, 0xFFC83D, 0x5BC0EB, 0x7AE582 };
            for (int i = 0; i < 4; i++)
                using (SolidBrush d = new SolidBrush(Palette.C(dots[i]))) g.FillEllipse(d, 77 + (i % 2) * 7, 131 + (i / 2) * 9, 5, 5);
            using (Pen ink = RoundPen(Palette.C(0xFF5C8A), 2f))
                g.DrawCurve(ink, new PointF[] { P(100, 144), P(116, 133), P(134, 146), P(154, 133), P(172, 141) });
            using (Pen ink2 = RoundPen(Palette.C(0x5BC0EB), 1.8f))
                g.DrawArc(ink2, 142, 132, 22, 14, 0, 220);
        }

        void DrawBook(Graphics g, float t, float flip, int dir)
        {
            using (GraphicsPath cov = RoundRect(72, 125, 116, 31, 4))
                FillDrawPath(g, cov, Palette.C(0x3A86A8), Palette.C(0x1D4E66), 2.2f);
            using (GraphicsPath lp = RoundRect(77, 123, 52, 30, 3))
                FillDrawPath(g, lp, Palette.C(0xFFF9EC), Palette.C(0x8D7B68), 1.5f);
            using (GraphicsPath rp = RoundRect(131, 123, 52, 30, 3))
                FillDrawPath(g, rp, Palette.C(0xFFF9EC), Palette.C(0x8D7B68), 1.5f);
            using (Pen tx = RoundPen(Palette.C(0xC9B99F), 1.5f))
                for (int i = 0; i < 4; i++)
                {
                    g.DrawLine(tx, 84, 130 + i * 5, 122, 130 + i * 5);
                    g.DrawLine(tx, 138, 130 + i * 5, 176, 130 + i * 5);
                }
            using (SolidBrush rib = new SolidBrush(Palette.C(0xE63946)))
                g.FillPolygon(rib, new PointF[] { P(128, 152), P(133, 152), P(133, 162), P(130.5f, 159), P(128, 162) });
            if (flip > 0f) // lembaran halaman melengkung saat di-scroll
            {
                float k = dir >= 0 ? flip : 1f - flip;
                float px = 178 - k * 96;
                float arch = (float)Math.Sin(flip * Math.PI) * 14f;
                using (GraphicsPath page = new GraphicsPath())
                {
                    page.AddBezier(130, 123, 130 + (px - 130) * 0.5f, 114 - arch, px, 118 - arch, px, 126);
                    page.AddLine(px, 126, px, 151);
                    page.AddBezier(px, 151, px, 144 - arch * 0.5f, 130 + (px - 130) * 0.5f, 146 - arch * 0.5f, 130, 152);
                    page.CloseFigure();
                    FillDrawPath(g, page, Palette.C(0xFFFDF5), Palette.C(0x8D7B68), 1.5f);
                }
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
            ApplyMomen(f, now);
            f.Sleepy = IsLarut(Clock(now)) && !chasing;
            if (petting) f.Eyes = 2;

            float sway = (float)Math.Sin(t * 3) * 6f;
            Color far = Blend(pal.Body, pal.Outline, 0.25f);

            bool idleAct = wIdleAct && wState == Walk.Diam && !chasing;
            if (pal.Kind == 1 && wState == Walk.Diam && !chasing && !idleAct && t % 10f < 3f) Chew(f, t); // hamster ngemil pas berhenti
            if (pal.Kind == 0 && idleAct) { f.Eyes = 1; f.Tongue = true; }     // kucing jilat kaki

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
            DrawSmallHead(g, f, 148, 66 - bob);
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

        // ekor per spesies: kucing = tipis, hamster = tidak kelihatan
        void DrawTail(Graphics g, PointF p0, PointF p1, PointF p2, PointF p3, float w)
        {
            if (pal.Kind == 1) return;
            using (Pen a = RoundPen(pal.Outline, w)) g.DrawBezier(a, p0, p1, p2, p3);
            using (Pen b = RoundPen(pal.Body, w - 5)) g.DrawBezier(b, p0, p1, p2, p3);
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
        ToolStripMenuItem miNow, miShow, miCounter, miMouse, miThrough, miStartup, miWalk, miChat;
        List<ToolStripMenuItem> themeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> kindItems = new List<ToolStripMenuItem>();
        ToolStripMenuItem title;
        static readonly string[] KindEmoji = { "\U0001F431", "\U0001F439", "\U0001F98A" };

        void SetTheme(int idx)
        {
            cfg.Theme = idx; pal = Palette.All[idx]; SyncMenu(); SaveCfg();
            Icon old = trayIcon; trayIcon = MakeIcon(); tray.Icon = trayIcon;
            if (obsWin != null) obsWin.Icon = trayIcon;
            old.Dispose();
        }
        List<ToolStripMenuItem> sizeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> modeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> hpItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> kagetItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> breakItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> obsItems = new List<ToolStripMenuItem>();
        ToolStripMenuItem miGreet, miMomen, miBaterai, miAksClover;
        List<ToolStripMenuItem> emoteItems = new List<ToolStripMenuItem>();
        ToolStripMenuItem miScene, miSceneClose, miLive, miLagu;
        List<ToolStripMenuItem> sceneItems = new List<ToolStripMenuItem>(), sceneKeyItems = new List<ToolStripMenuItem>();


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
            miChat = new ToolStripMenuItem("Chat ke penonton...", null, delegate { OpenChat(); });
            menu.Items.Add(miChat);
            ToolStripMenuItem emo = new ToolStripMenuItem("Emote");
            for (int i = 0; i < EmoteName.Length; i++)
            {
                int k = i + 1;
                ToolStripMenuItem it = new ToolStripMenuItem(EmoteName[i], null, delegate { Emote(k); });
                emoteItems.Add(it); emo.DropDownItems.Add(it);
            }
            menu.Items.Add(emo);
            miScene = new ToolStripMenuItem("Papan scene");
            int[] sceneMins = { 3, 5, 10, 15, 0 };
            for (int s = 1; s <= 1; s++)
            {
                int ss = s;
                ToolStripMenuItem sub = new ToolStripMenuItem(SceneName[s]);
                foreach (int mn in sceneMins)
                {
                    int mm = mn;
                    ToolStripMenuItem it = new ToolStripMenuItem(mm == 0 ? "Tanpa timer" : mm + " menit", null, delegate { SetScene(ss, mm); });
                    if (mm == 5) sceneKeyItems.Add(it);
                    sub.DropDownItems.Add(it);
                }
                sceneItems.Add(sub); miScene.DropDownItems.Add(sub);
            }
            ToolStripMenuItem brb = new ToolStripMenuItem("BRB...", null, delegate { OpenBrb(); }); // atur keterangan & waktu
            sceneItems.Add(brb); sceneKeyItems.Add(brb); miScene.DropDownItems.Add(brb);
            ToolStripMenuItem end = new ToolStripMenuItem(SceneName[3], null, delegate { SetScene(3, 0); });
            sceneItems.Add(end); sceneKeyItems.Add(end); miScene.DropDownItems.Add(end);
            miScene.DropDownItems.Add(new ToolStripSeparator());
            miSceneClose = new ToolStripMenuItem("Tutup papan", null, delegate { SetScene(0, 0); });
            sceneKeyItems.Add(miSceneClose); miScene.DropDownItems.Add(miSceneClose);
            menu.Items.Add(miScene);
            miLive = new ToolStripMenuItem("Timer live", null, delegate { SetLive(!Live); });
            menu.Items.Add(miLive);
            miLagu = new ToolStripMenuItem("Tampilkan lagu Spotify", null, delegate { cfg.Lagu = !cfg.Lagu; SyncMenu(); SaveCfg(); });
            menu.Items.Add(miLagu);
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
            ToolStripMenuItem kg = new ToolStripMenuItem("Kaget sama suara keras");
            for (int i = 0; i < KagetName.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(KagetName[i], null, delegate { cfg.Kaget = idx; SyncMenu(); SaveCfg(); });
                kagetItems.Add(it); kg.DropDownItems.Add(it);
            }
            kg.DropDownItems.Add(new ToolStripSeparator());
            kg.DropDownItems.Add(new ToolStripMenuItem("Coba sekarang", null, delegate { Startle(); }));
            menu.Items.Add(kg);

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

            ToolStripMenuItem mom = new ToolStripMenuItem("Momen & baterai");
            miMomen = new ToolStripMenuItem("Kostum & ucapan hari besar", null, delegate { cfg.Momen = !cfg.Momen; SyncMenu(); SaveCfg(); });
            mom.DropDownItems.Add(miMomen);
            mom.DropDownItems.Add(new ToolStripSeparator());
            miBaterai = new ToolStripMenuItem("Reaksi baterai laptop", null, delegate { cfg.Baterai = !cfg.Baterai; if (!cfg.Baterai) batLow = false; SyncMenu(); SaveCfg(); });
            mom.DropDownItems.Add(miBaterai);
            menu.Items.Add(mom);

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
            ToolStripMenuItem aks = new ToolStripMenuItem("Aksesori khas");
            miAksClover = new ToolStripMenuItem("Semanggi di telinga", null, delegate { cfg.AksSemanggi = !cfg.AksSemanggi; SyncMenu(); SaveCfg(); });
            aks.DropDownItems.Add(miAksClover);
            menu.Items.Add(aks);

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
            ToolStripMenuItem obsMenu = new ToolStripMenuItem("Mode OBS (Green Screen)");
            for (int i = 0; i < ObsName.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(ObsName[i], null, delegate { SetObsMode(idx); });
                obsItems.Add(it); obsMenu.DropDownItems.Add(it);
            }
            miStartup = new ToolStripMenuItem("Jalan saat Windows mulai", null, delegate { SetStartup(!GetStartup()); SyncMenu(); });
            menu.Items.Add(miShow);
            menu.Items.Add(miCounter);
            menu.Items.Add(miMouse);
            menu.Items.Add(miThrough);
            menu.Items.Add(obsMenu);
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
            for (int i = 0; i < kagetItems.Count; i++) kagetItems[i].Checked = i == cfg.Kaget;
            foreach (ToolStripMenuItem it in breakItems) it.Checked = (int)it.Tag == cfg.BreakMin;
            miGreet.Checked = cfg.Greet;
            miAksClover.Checked = cfg.AksSemanggi;
            miMomen.Checked = cfg.Momen;
            for (int i = 0; i < sceneItems.Count; i++) sceneItems[i].Checked = scene == i + 1;
            miSceneClose.Enabled = scene > 0;
            miLive.Checked = Live;
            miLagu.Checked = cfg.Lagu;
            miLive.Text = Live ? "Timer live (" + LiveText(DateTime.Now) + ")" : "Timer live";
            miLive.ShortcutKeyDisplayString = EmoteKeyOff ? "" : cfg.EmoteKey + "+9";
            string[] sk = { "6", "7", "8", "0" }; // starting soon 5 mnt, BRB 5 mnt, ending, tutup
            for (int i = 0; i < sceneKeyItems.Count; i++) sceneKeyItems[i].ShortcutKeyDisplayString = EmoteKeyOff ? "" : cfg.EmoteKey + "+" + sk[i];
            for (int i = 0; i < emoteItems.Count; i++)
                emoteItems[i].ShortcutKeyDisplayString = EmoteKeyOff ? "" : cfg.EmoteKey + "+" + (i + 1) + (emoteKeyOk || emoteKeyReg == null ? "" : " (bentrok?)");
            miBaterai.Checked = cfg.Baterai;
            miNow.Text = "Sekarang: " + detected;
            miChat.ShortcutKeyDisplayString = ChatKeyOff ? "" : chatKeyOk || chatKeyReg == null ? cfg.ChatKey : cfg.ChatKey + " (bentrok)";
            miShow.Text = Visible ? "Sembunyikan" : "Tampilkan";
            miWalk.Checked = cfg.Walk;
            miCounter.Checked = cfg.Counter;
            miMouse.Checked = cfg.Mouse;
            miThrough.Checked = cfg.ClickThrough;
            for (int i = 0; i < obsItems.Count; i++) obsItems[i].Checked = i == cfg.ObsMode;
            miStartup.Checked = GetStartup();
        }

        void ToggleVisible()
        {
            if (Visible)
            {
                Hide();
                if (away) { away = false; walker.Hide(); }
            }
            else
            {
                Show(); Tick();
            }
        }

        void ShowMenu()
        {
            Native.SetForegroundWindow(Visible ? Handle : (obsWin != null && obsWin.Visible ? obsWin.Handle : Handle));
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
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr hSection, uint offset);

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
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, int mods, int vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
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
