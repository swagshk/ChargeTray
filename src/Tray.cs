using System.Collections.Generic;
using System.Text;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

class Tray : ApplicationContext
{
    ContextMenuStrip menu = new ContextMenuStrip();
    Timer timer = new Timer
    {
        Interval = 15000
    };
    Control ui = new Control();
    bool busy, closed;
    const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    Tray()
    {
        ui.CreateControl();
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Обновить сейчас", null, delegate
        {
            Poll();
        });
        var auto = new ToolStripMenuItem("Запускать при входе в Windows");
        using (var k = Registry.CurrentUser.OpenSubKey(run))
            auto.Checked = k != null && k.GetValue("ChargeTray") != null;
        auto.Click += delegate
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(run))
                {
                    if (auto.Checked)
                        k.DeleteValue("ChargeTray", false);
                    else
                        k.SetValue("ChargeTray", "\"" + Application.ExecutablePath + "\" --tray");
                    auto.Checked = !auto.Checked;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message);
            }
        };
        menu.Items.Add(auto);
        menu.Items.Add("Настройки панели задач", null, delegate
        {
            System.Diagnostics.Process.Start("ms-settings:taskbar");
        });
        menu.Items.Add("Выход", null, delegate
        {
            ExitThread();
        });
        strip.ContextMenuStrip = menu;
        strip.Listen();
        timer.Tick += delegate
        {
            strip.AlignBar();
            Poll();
        };
        timer.Start();
        Poll();
    }

    void Poll()
    {
        if (busy)
            return;
        busy = true;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate (object state)
        {
            List<Reading> items;
            try
            {
                items = Devices.Read();
            }
            catch (Exception)
            {
                Hid.dirty = true;
                items = null;
            }

            try
            {
                ui.BeginInvoke((Action)delegate
                {
                    if (closed)
                        return;
                    if (items != null)
                        Apply(items);
                    busy = false;
                });
            }
            catch (InvalidOperationException)
            {
            }
        });
    }

    int rows;
    string signature;
    void Apply(List<Reading> devices)
    {
        if (devices.Count == 0)
            devices.Add(new Reading("Нет данных / No battery data", "battery", -1));
        string key = String.Join("\n", devices.ConvertAll(d => d.Kind + d.Label));
        if (signature == key || menu.Visible)
            return;
        signature = key;
        while (rows > 0)
        {
            menu.Items[0].Dispose();
            rows--;
        }

        foreach (var d in devices)
        {
            var item = new ToolStripMenuItem(d.Label.Replace("&", "&&"));
            menu.Items.Insert(rows++, item);
        }

        strip.items = devices;
        strip.AlignBar();
        strip.Invalidate();
    }

    Strip strip = new Strip();
    protected override void ExitThreadCore()
    {
        closed = true;
        strip.Dispose();
        timer.Dispose();
        menu.Dispose();
        ui.Dispose();
        base.ExitThreadCore();
    }

    [STAThread]
    static void Main()
    {
        bool first;
        using (var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "Local\\ChargeTray_Show_v2", out first))
        {
            if (!first)
                return;
            Application.EnableVisualStyles();
            Application.Run(new Tray());
        }
    }
}

class Strip : Form
{
    delegate void WinEvent(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint tid, uint time);
    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr mod, WinEvent cb, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hwnd, IntPtr pid);
    readonly Timer delay = new Timer
    {
        Interval = 90
    };
    WinEvent callback;
    IntPtr focus, location, bar, tray, active;
    uint shellThread;
    public void Listen()
    {
        callback = Changed;
        delay.Tick += delegate
        {
            delay.Stop();
            AlignBar();
        };
        focus = SetWinEventHook(3, 3, IntPtr.Zero, callback, 0, 0, 0);
        AlignBar();
    }

    void Changed(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint tid, uint time)
    {
        if (ev == 3 || hwnd == bar || hwnd == tray)
            delay.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (focus != IntPtr.Zero)
                UnhookWinEvent(focus);
            if (location != IntPtr.Zero)
                UnhookWinEvent(location);
            focus = location = IntPtr.Zero;
            delay.Dispose();
        }

        base.Dispose(disposing);
    }

    [DllImport("user32.dll")]
    static extern IntPtr FindWindow(string c, string n);
    [DllImport("user32.dll")]
    static extern IntPtr FindWindowEx(IntPtr h, IntPtr after, string c, string n);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    struct RECT
    {
        public int l, t, r, b;
    }

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")]
    static extern int GetClassName(IntPtr hwnd, StringBuilder s, int n);
    static bool Desktop(IntPtr hwnd)
    {
        var s = new StringBuilder(128);
        GetClassName(hwnd, s, 128);
        return s.ToString() == "WorkerW" || s.ToString() == "Progman";
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x219)
            Hid.dirty = true;
        if (m.Msg == 0x1a || m.Msg == 0x31a)
            Theme();
        if (m.Msg == 0x21)
        {
            m.Result = (IntPtr)3;
            return;
        }

        if (m.Msg == 0x201 || m.Msg == 0x202 || m.Msg == 0x203)
        {
            m.Result = IntPtr.Zero;
            return;
        }

        base.WndProc(ref m);
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var c = base.CreateParams;
            c.ExStyle |= 0x08000080;
            return c;
        }
    }

    public List<Reading> items = new List<Reading>
    {
        new Reading("ChargeTray", "battery", -1)
    };
    int Slots
    {
        get
        {
            return Math.Min(4, items.Count);
        }
    }

    public Strip()
    {
        Text = "ChargeTray • Заряд";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        Cursor = Cursors.Default;
        Theme();
    }

    public void Theme()
    {
        bool light = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0)) == 1;
        BackColor = light ? Color.FromArgb(240, 240, 240) : Color.FromArgb(28, 28, 28);
        ForeColor = light ? Color.Black : Color.White;
    }

    public void AlignBar()
    {
        bar = FindWindow("Shell_TrayWnd", null);
        tray = FindWindowEx(bar, IntPtr.Zero, "TrayNotifyWnd", null);
        uint thread = GetWindowThreadProcessId(bar, IntPtr.Zero);
        if (thread != shellThread)
        {
            if (location != IntPtr.Zero)
                UnhookWinEvent(location);
            shellThread = thread;
            location = thread == 0 ? IntPtr.Zero : SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, callback, 0, thread, 0);
        }

        RECT r, f;
        if (!GetWindowRect(tray, out r))
        {
            Hide();
            return;
        }

        var s = Screen.FromHandle(bar).Bounds;
        var h = GetForegroundWindow();
        if (r.t >= s.Bottom - 3 || r.b <= s.Top + 3 || (h != bar && !IsIconic(h) && GetWindowRect(h, out f) && f.l <= s.Left && f.r >= s.Right && f.t <= s.Top && f.b >= s.Bottom && !Desktop(h)))
        {
            Hide();
            return;
        }

        var box = new Rectangle(r.l - Slots * 66, (r.t + r.b) / 2 - 14, Slots * 66, 28);
        bool raise = Bounds != box || !Visible || active != h;
        active = h;
        if (Bounds != box)
            Bounds = box;
        if (!Visible)
            Show();
        if (raise && (ContextMenuStrip == null || !ContextMenuStrip.Visible))
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < Slots; i++)
        {
            var d = items[i];
            g.ResetTransform();
            g.TranslateTransform(66 * i, 0);
            using (var p = new Pen(ForeColor, 1.15f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                if (d.Kind == "mouse")
                {
                    g.DrawArc(p, 6, 6, 11, 15, 0, 180);
                    g.DrawArc(p, 6, 6, 11, 12, 180, 180);
                    g.DrawLine(p, 6, 12, 6, 13.5f);
                    g.DrawLine(p, 17, 12, 17, 13.5f);
                    g.DrawLine(p, 11.5f, 9, 11.5f, 12);
                }
                else if (d.Kind == "audio")
                {
                    g.DrawArc(p, 4, 7, 14, 14, 180, 180);
                    g.DrawLine(p, 4, 14, 4, 18);
                    g.DrawLine(p, 18, 14, 18, 18);
                    g.DrawRectangle(p, 4, 14, 3, 6);
                    g.DrawRectangle(p, 15, 14, 3, 6);
                }
                else if (d.Kind == "key")
                {
                    g.DrawRectangle(p, 2, 8, 18, 12);
                    for (int j = 5; j < 19; j += 3)
                    {
                        g.DrawLine(p, j, 11, j, 11.4f);
                        g.DrawLine(p, j, 14, j, 14.4f);
                    }

                    g.DrawLine(p, 7, 17, 15, 17);
                }
                else
                {
                    g.DrawRectangle(p, 3, 9, 14, 10);
                    g.DrawLine(p, 19, 12, 19, 16);
                    if (d.Level > 0)
                        using (var b = new SolidBrush(ForeColor))
                            g.FillRectangle(b, 5, 11, d.Level / 10f, 6);
                }
            }

            g.ResetTransform();
            TextRenderer.DrawText(g, d.Percent, Font, new Rectangle(23 + i * 66, 0, 42, 28), ForeColor, BackColor, TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
