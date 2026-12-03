// =============================================================
//  Kucing Ketik - kucing desktop yang ikut ngetik waktu kamu ngetik
//  Build: jalankan build.bat  (pakai csc bawaan Windows, tanpa install apa-apa)
// =============================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Kucing Ketik")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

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

        public Palette(string name, int body, int outline, int stripe, int belly, int innerEar, int eye, bool pupil, bool stripes)
        {
            Name = name; Body = C(body); Outline = C(outline); Stripe = C(stripe);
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
        };
    }

    // ---------------------------------------------------------
    //  PENGATURAN (disimpan di %APPDATA%\KucingKetik\settings.ini)
    // ---------------------------------------------------------
    class Settings
    {
        public int X = int.MinValue, Y = int.MinValue;
        public int Size = 1;        // 0 kecil, 1 sedang, 2 besar
        public int Theme = 0;
        public bool Counter = true;
        public bool Mouse = true;
        public bool ClickThrough = false;
        public long Total = 0;

        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KucingKetik"); } }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "X": int.TryParse(v, out s.X); break;
                        case "Y": int.TryParse(v, out s.Y); break;
                        case "Size": int.TryParse(v, out s.Size); break;
                        case "Theme": int.TryParse(v, out s.Theme); break;
                        case "Counter": s.Counter = v == "1"; break;
                        case "Mouse": s.Mouse = v == "1"; break;
                        case "ClickThrough": s.ClickThrough = v == "1"; break;
                        case "Total": long.TryParse(v, out s.Total); break;
                    }
                }
            }
            catch { }
            if (s.Size < 0 || s.Size > 2) s.Size = 1;
            if (s.Theme < 0 || s.Theme >= Palette.All.Length) s.Theme = 0;
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new string[] {
                    "X=" + X, "Y=" + Y, "Size=" + Size, "Theme=" + Theme,
                    "Counter=" + (Counter ? "1" : "0"), "Mouse=" + (Mouse ? "1" : "0"),
                    "ClickThrough=" + (ClickThrough ? "1" : "0"), "Total=" + Total });
            }
            catch { }
        }
    }

    // ---------------------------------------------------------
    //  JENDELA KUCING
    // ---------------------------------------------------------
    class CatForm : Form
    {
        // ukuran kanvas dasar (semua koordinat gambar pakai ukuran ini)
        const int BW = 260, BH = 200;
        static readonly float[] SizeMul = { 0.7f, 1.0f, 1.4f };
        static readonly string[] SizeName = { "Kecil", "Sedang", "Besar" };

        // berapa detik nganggur sebelum kucing tidur
        const double SleepAfterSeconds = 25;

        Settings cfg;
        Palette pal;
        float dpi = 1f, scale = 1f;
        Bitmap canvas;
        System.Windows.Forms.Timer timer;
        NotifyIcon tray;
        ContextMenuStrip menu;
        Icon trayIcon;

        // hook keyboard & mouse global (hanya mendeteksi "ada tombol ditekan", tidak menyimpan apa yang diketik)
        delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);
        LowLevelProc kbProc, msProc;
        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;

        Dictionary<int, DateTime> heldL = new Dictionary<int, DateTime>();
        Dictionary<int, DateTime> heldR = new Dictionary<int, DateTime>();
        Queue<DateTime> recent = new Queue<DateTime>();
        DateTime leftUntil = DateTime.MinValue, rightUntil = DateTime.MinValue;
        DateTime lastInput = DateTime.Now, hlUntil = DateTime.MinValue;
        DateTime nextBlink = DateTime.Now.AddSeconds(3), blinkEnd = DateTime.MinValue;
        DateTime startTime = DateTime.Now;
        int hlKey = -1, frame = 0;
        float leftT = 0f, rightT = 0f;
        Random rnd = new Random();

        public CatForm()
        {
            cfg = Settings.Load();
            pal = Palette.All[cfg.Theme];

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "Kucing Ketik";

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            ApplySize(false);
            PlaceWindow();

            BuildMenu();
            trayIcon = MakeIcon();
            tray = new NotifyIcon();
            tray.Icon = trayIcon;
            tray.Text = "Kucing Ketik";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ToggleVisible(); };

            MouseDown += OnCatMouseDown;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000; // WS_EX_LAYERED  (transparan per-piksel)
                cp.ExStyle |= 0x80;    // WS_EX_TOOLWINDOW (tidak muncul di Alt+Tab)
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyClickThrough();

            kbProc = KeyboardHook;
            msProc = MouseHook;
            IntPtr mod = GetModuleHandle(null);
            kbHook = SetWindowsHookEx(13, kbProc, mod, 0); // WH_KEYBOARD_LL
            msHook = SetWindowsHookEx(14, msProc, mod, 0); // WH_MOUSE_LL

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 33; // ~30 fps
            timer.Tick += delegate { Tick(); };
            timer.Start();
            Tick();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (timer != null) timer.Stop();
            if (kbHook != IntPtr.Zero) UnhookWindowsHookEx(kbHook);
            if (msHook != IntPtr.Zero) UnhookWindowsHookEx(msHook);
            cfg.X = Left; cfg.Y = Top;
            cfg.Save();
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosing(e);
        }

        // ---------------- ukuran & posisi ----------------
        void ApplySize(bool keepBottomRight)
        {
            int oldR = Right, oldB = Bottom;
            scale = SizeMul[cfg.Size] * dpi;
            int w = (int)Math.Ceiling(BW * scale), h = (int)Math.Ceiling(BH * scale);
            if (canvas != null) canvas.Dispose();
            canvas = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            Size = new Size(w, h);
            if (keepBottomRight) Location = new Point(oldR - w, oldB - h);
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
            return CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && cfg.Mouse)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x201 || msg == 0x204) Hit(1, false); // klik kiri / kanan -> tangan kanan
            }
            return CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        void Hit(int side, bool count)
        {
            DateTime now = DateTime.Now;
            lastInput = now;
            if (count) cfg.Total++;
            if (side == 0 || side == 2) { leftUntil = now.AddMilliseconds(90); hlKey = rnd.Next(3) * 10 + rnd.Next(5); }
            if (side == 1 || side == 2) { rightUntil = now.AddMilliseconds(90); hlKey = rnd.Next(3) * 10 + 5 + rnd.Next(5); }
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

        // ---------------- loop animasi ----------------
        void Tick()
        {
            DateTime now = DateTime.Now;
            DropStale(heldL, now); DropStale(heldR, now);
            while (recent.Count > 0 && (now - recent.Peek()).TotalSeconds > 1) recent.Dequeue();

            bool sleeping = (now - lastInput).TotalSeconds > SleepAfterSeconds;
            float tl = (sleeping || heldL.Count > 0 || now < leftUntil) ? 1f : 0f;
            float tr = (sleeping || heldR.Count > 0 || now < rightUntil) ? 1f : 0f;
            float speed = sleeping ? 0.08f : 0.65f;
            leftT += (tl - leftT) * speed;
            rightT += (tr - rightT) * speed;

            if (now >= nextBlink) { blinkEnd = now.AddMilliseconds(140); nextBlink = now.AddMilliseconds(2500 + rnd.Next(3500)); }

            if (++frame % 900 == 0) cfg.Save(); // simpan tiap ~30 detik

            if (Visible) Render(now, sleeping);
        }

        void Render(DateTime now, bool sleeping)
        {
            float t = (float)(now - startTime).TotalSeconds;
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.ScaleTransform(scale, scale);
                DrawScene(g, now, t, sleeping);
            }
            Present(canvas);
        }

        // ---------------------------------------------------------
        //  GAMBAR KUCING  (kanvas 260 x 200)
        // ---------------------------------------------------------
        static PointF P(float x, float y) { return new PointF(x, y); }
        static PointF Lerp(PointF a, PointF b, float k) { return new PointF(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k); }

        Pen RoundPen(Color c, float w)
        {
            Pen p = new Pen(c, w);
            p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            return p;
        }

        void FillDrawEllipse(Graphics g, Color fill, Pen outline, float x, float y, float w, float h)
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, x, y, w, h);
            if (outline != null) g.DrawEllipse(outline, x, y, w, h);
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

        void DrawScene(Graphics g, DateTime now, float t, bool sleeping)
        {
            float breathe = (float)Math.Sin(t * 2.2) * 1.2f;
            float hy = (sleeping ? 5f : 0f) - breathe * 0.6f;
            bool fast = recent.Count >= 6;

            using (Pen ol = RoundPen(pal.Outline, 3f))
            {
                // ekor
                float sway = sleeping ? (float)Math.Sin(t * 0.8) * 3f : (float)Math.Sin(t * (fast ? 6 : 2.5)) * 9f;
                PointF p0 = P(186, 160), p1 = P(232, 158), p2 = P(236 + sway, 118), p3 = P(220 + sway * 1.3f, 88);
                using (Pen a = RoundPen(pal.Outline, 17)) g.DrawBezier(a, p0, p1, p2, p3);
                using (Pen b = RoundPen(pal.Body, 12)) g.DrawBezier(b, p0, p1, p2, p3);

                // badan
                FillDrawEllipse(g, pal.Body, ol, 58, 90 - breathe, 144, 112);
                FillDrawEllipse(g, pal.Belly, null, 98, 122 - breathe, 64, 56);

                // kepala
                DrawHead(g, ol, hy, sleeping || now < blinkEnd, fast);
            }

            // meja & keyboard
            DrawDesk(g, now);

            // tangan
            PointF lp = Lerp(P(90, 112), P(101, 142), leftT);
            PointF rp = Lerp(P(170, 112), P(159, 142), rightT);
            DrawArm(g, P(96, 128 - breathe), lp);
            DrawArm(g, P(164, 128 - breathe), rp);
            DrawPaw(g, lp, leftT, now < leftUntil);
            DrawPaw(g, rp, rightT, now < rightUntil);

            // Zzz
            if (sleeping)
            {
                for (int i = 0; i < 3; i++)
                {
                    float ph = (t * 0.5f + i / 3f) % 1f;
                    int alpha = (int)(255 * Math.Sin(ph * Math.PI));
                    using (Font f = new Font("Segoe UI", 10 + ph * 9, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, pal.Outline)))
                        g.DrawString("z", f, b, 184 + ph * 34, 46 - ph * 42);
                }
            }
        }

        void DrawHead(Graphics g, Pen ol, float hy, bool eyesClosed, bool fast)
        {
            // telinga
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

            FillDrawEllipse(g, pal.Body, ol, 70, 30 + hy, 120, 96);

            // belang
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

            // pipi merona
            using (SolidBrush blush = new SolidBrush(Color.FromArgb(90, 255, 120, 140)))
            {
                g.FillEllipse(blush, 86, 92 + hy, 18, 9);
                g.FillEllipse(blush, 156, 92 + hy, 18, 9);
            }

            // mata
            float look = fast ? 2.5f : 0f; // kalau ngetik cepat, lirik ke keyboard
            DrawEye(g, 108, 80 + hy, eyesClosed, look);
            DrawEye(g, 152, 80 + hy, eyesClosed, look);

            // hidung & mulut
            using (SolidBrush nose = new SolidBrush(Palette.C(0xE8838F)))
            {
                PointF[] n = { P(125, 94 + hy), P(135, 94 + hy), P(130, 100 + hy) };
                g.FillPolygon(nose, n);
            }
            using (Pen m = RoundPen(pal.Outline, 2.2f))
            {
                g.DrawArc(m, 123, 96 + hy, 7, 7, 0, 180);
                g.DrawArc(m, 130, 96 + hy, 7, 7, 0, 180);
            }

            // kumis
            using (Pen w = RoundPen(Color.FromArgb(170, pal.Outline), 1.6f))
            {
                g.DrawLine(w, 98, 96 + hy, 64, 91 + hy);
                g.DrawLine(w, 98, 101 + hy, 64, 104 + hy);
                g.DrawLine(w, 162, 96 + hy, 196, 91 + hy);
                g.DrawLine(w, 162, 101 + hy, 196, 104 + hy);
            }
        }

        void DrawEye(Graphics g, float cx, float cy, bool closed, float look)
        {
            if (closed)
            {
                using (Pen p = RoundPen(pal.Outline, 3f)) g.DrawArc(p, cx - 7, cy - 4, 14, 10, 20, 140);
                return;
            }
            using (SolidBrush e = new SolidBrush(pal.Eye)) g.FillEllipse(e, cx - 6.5f, cy - 8.5f, 13, 17);
            if (pal.Pupil)
                using (SolidBrush p = new SolidBrush(Palette.C(0x1A1A1A))) g.FillEllipse(p, cx - 2f, cy - 6.5f + look, 4, 13);
            using (SolidBrush w = new SolidBrush(Color.White))
            {
                g.FillEllipse(w, cx - 3.5f, cy - 7f + look, 5, 5);
                g.FillEllipse(w, cx + 1.5f, cy + 1.5f + look, 2.5f, 2.5f);
            }
        }

        void DrawDesk(Graphics g, DateTime now)
        {
            using (GraphicsPath desk = RoundRect(6, 150, 248, 46, 10))
            using (SolidBrush b = new SolidBrush(Palette.C(0x8B5E3C)))
            using (Pen o = RoundPen(Palette.C(0x4E3220), 2.5f))
            {
                g.FillPath(b, desk);
                using (SolidBrush top = new SolidBrush(Palette.C(0xA8744D))) g.FillRectangle(top, 9, 151.5f, 242, 7);
                g.DrawPath(o, desk);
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

            // keyboard
            using (GraphicsPath kb = RoundRect(64, 134, 132, 24, 5))
            using (SolidBrush b = new SolidBrush(Palette.C(0x3B3F46)))
            using (Pen o = RoundPen(Palette.C(0x1F2226), 2f))
            {
                g.FillPath(b, kb);
                g.DrawPath(o, kb);
            }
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

        void DrawArm(Graphics g, PointF shoulder, PointF paw)
        {
            using (Pen a = RoundPen(pal.Outline, 19)) g.DrawLine(a, shoulder, paw);
            using (Pen b = RoundPen(pal.Body, 14)) g.DrawLine(b, shoulder, paw);
        }

        void DrawPaw(Graphics g, PointF c, float down, bool impact)
        {
            using (Pen ol = RoundPen(pal.Outline, 2.5f))
                FillDrawEllipse(g, pal.Body, ol, c.X - 11, c.Y - 8.5f, 22, 17);

            if (down < 0.5f)
            {
                // tangan diangkat -> kelihatan "toe beans"
                using (SolidBrush pad = new SolidBrush(Palette.C(0xF29BA8)))
                {
                    g.FillEllipse(pad, c.X - 4.5f, c.Y - 0.5f, 9, 6.5f);
                    g.FillEllipse(pad, c.X - 8f, c.Y - 5.5f, 4, 4);
                    g.FillEllipse(pad, c.X - 2f, c.Y - 7f, 4, 4);
                    g.FillEllipse(pad, c.X + 4f, c.Y - 5.5f, 4, 4);
                }
            }
            else
            {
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
        }

        // ---------------------------------------------------------
        //  MENU (klik kanan kucing / ikon di tray)
        // ---------------------------------------------------------
        ToolStripMenuItem miShow, miCounter, miMouse, miThrough, miStartup;
        List<ToolStripMenuItem> themeItems = new List<ToolStripMenuItem>();
        List<ToolStripMenuItem> sizeItems = new List<ToolStripMenuItem>();

        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            ToolStripMenuItem title = new ToolStripMenuItem("🐱 Kucing Ketik");
            title.Enabled = false;
            menu.Items.Add(title);
            menu.Items.Add(new ToolStripSeparator());

            miShow = new ToolStripMenuItem("Sembunyikan", null, delegate { ToggleVisible(); });
            menu.Items.Add(miShow);

            ToolStripMenuItem theme = new ToolStripMenuItem("Warna");
            for (int i = 0; i < Palette.All.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(Palette.All[i].Name, null, delegate
                {
                    cfg.Theme = idx; pal = Palette.All[idx]; SyncMenu(); cfg.Save();
                    Icon old = trayIcon; trayIcon = MakeIcon(); tray.Icon = trayIcon; old.Dispose();
                });
                themeItems.Add(it); theme.DropDownItems.Add(it);
            }
            menu.Items.Add(theme);

            ToolStripMenuItem size = new ToolStripMenuItem("Ukuran");
            for (int i = 0; i < SizeName.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(SizeName[i], null, delegate
                {
                    cfg.Size = idx; ApplySize(true); SyncMenu(); cfg.Save();
                });
                sizeItems.Add(it); size.DropDownItems.Add(it);
            }
            menu.Items.Add(size);

            menu.Items.Add(new ToolStripSeparator());
            miCounter = new ToolStripMenuItem("Tampilkan penghitung", null, delegate { cfg.Counter = !cfg.Counter; SyncMenu(); cfg.Save(); });
            miMouse = new ToolStripMenuItem("Ikut klik mouse", null, delegate { cfg.Mouse = !cfg.Mouse; SyncMenu(); cfg.Save(); });
            miThrough = new ToolStripMenuItem("Tembus klik (kunci posisi)", null, delegate { cfg.ClickThrough = !cfg.ClickThrough; ApplyClickThrough(); SyncMenu(); cfg.Save(); });
            miStartup = new ToolStripMenuItem("Jalan saat Windows mulai", null, delegate { SetStartup(!GetStartup()); SyncMenu(); });
            menu.Items.Add(miCounter);
            menu.Items.Add(miMouse);
            menu.Items.Add(miThrough);
            menu.Items.Add(miStartup);
            menu.Items.Add(new ToolStripMenuItem("Reset penghitung", null, delegate { cfg.Total = 0; cfg.Save(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Keluar", null, delegate { Close(); }));

            menu.Opening += delegate { SyncMenu(); };
            SyncMenu();
        }

        void SyncMenu()
        {
            for (int i = 0; i < themeItems.Count; i++) themeItems[i].Checked = i == cfg.Theme;
            for (int i = 0; i < sizeItems.Count; i++) sizeItems[i].Checked = i == cfg.Size;
            miShow.Text = Visible ? "Sembunyikan" : "Tampilkan";
            miCounter.Checked = cfg.Counter;
            miMouse.Checked = cfg.Mouse;
            miThrough.Checked = cfg.ClickThrough;
            miStartup.Checked = GetStartup();
        }

        void ToggleVisible()
        {
            if (Visible) Hide(); else { Show(); TopMost = true; Tick(); }
        }

        void OnCatMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // geser jendela
                cfg.X = Left; cfg.Y = Top; cfg.Save();
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        void ApplyClickThrough()
        {
            int ex = GetWindowLong(Handle, -20);
            if (cfg.ClickThrough) ex |= 0x20; else ex &= ~0x20;
            SetWindowLong(Handle, -20, ex);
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
                using (Pen ol = RoundPen(pal.Outline, 5f))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.ScaleTransform(32f / 134f, 32f / 134f);
                    g.TranslateTransform(-63, -2);
                    DrawHead(g, ol, 0, false, false);
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }

        // ---------------------------------------------------------
        //  Win32: jendela transparan per-piksel
        // ---------------------------------------------------------
        void Present(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = SelectObject(memDc, hBmp);
            try
            {
                SIZE sz = new SIZE { cx = bmp.Width, cy = bmp.Height };
                POINT src = new POINT { x = 0, y = 0 };
                POINT dst = new POINT { x = Left, y = Top };
                BLENDFUNCTION bf = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                UpdateLayeredWindow(Handle, screenDc, ref dst, ref sz, memDc, ref src, 0, ref bf, 2);
            }
            finally
            {
                SelectObject(memDc, old);
                DeleteObject(hBmp);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int idx, int val);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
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
