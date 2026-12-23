using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

class Hid
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, [Out] char[] buffer, int size, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string path, uint access, int share, IntPtr security, int mode, uint flags, IntPtr template);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr p, [Out] ushort[] caps);
    [DllImport("hid.dll")]
    static extern bool HidD_GetFeature(SafeFileHandle h, [Out, In] byte[] buf, int size);
    [DllImport("hid.dll")]
    static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, int size);
    public static bool HasMouse, HasHeadset;
    public static int Mouse;
    public static bool Charging;
    static string[] paths;
    public static volatile bool dirty = true;
    static string[] Discover()
    {
        meters.Clear();
        Guid g = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        var found = new System.Collections.Generic.List<string>(3);
        char[] buf = new char[16384];
        while (CM_Get_Device_Interface_ListW(ref g, null, buf, buf.Length, 0) != 0)
        {
            if (buf.Length >= 131072)
            {
                dirty = true;
                return found.ToArray();
            }

            buf = new char[buf.Length * 2];
        }

        for (int i = 0; i < buf.Length && buf[i] != 0;)
        {
            int end = Array.IndexOf(buf, '\0', i);
            if (end < 0)
                break;
            string path = new string (buf, i, end - i).ToLowerInvariant();
            i = end + 1;
            bool alpha = path.Contains("vid_03f0&pid_098d");
            bool known = alpha || path.Contains("vid_36a7&pid_a868") || path.Contains("vid_36a7&pid_a869");
            using (var h = CreateFileW(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                IntPtr p;
                if (h.IsInvalid || !HidD_GetPreparsedData(h, out p))
                    continue;
                var c = new ushort[64];
                try
                {
                    HidP_GetCaps(p, c);
                    if (!known)
                    {
                        Inspect(path, h, p, c);
                        continue;
                    }
                }
                finally
                {
                    HidD_FreePreparsedData(p);
                }

                if (alpha ? (c[2] == 31 && c[3] == 31) : (c[1] == 65535 && c[4] == 65))
                    found.Add(path);
            }
        }

        return found.ToArray();
    }

    static readonly byte[] req = new byte[65], a = new byte[65], q = new byte[31], r = new byte[31];
    public static int Read()
    {
        int result = -1;
        Mouse = -1;
        Charging = false;
        if (dirty || paths == null)
        {
            dirty = false;
            paths = Discover();
            HasMouse = Array.Exists(paths, x => x.Contains("vid_36a7"));
            HasHeadset = Array.Exists(paths, x => x.Contains("vid_03f0"));
        }

        foreach (string path in paths)
        {
            bool alpha = path.Contains("vid_03f0");
            try
            {
                using (var h = CreateFileW(path, 0xc0000000u, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
                {
                    if (h.IsInvalid)
                    {
                        dirty = true;
                        continue;
                    }

                    if (!alpha)
                    {
                        req[3] = req[4] = 2;
                        req[6] = 131;
                        if (!HidD_SetFeature(h, req, 65))
                            continue;
                        for (int j = 0; j < 6; j++)
                        {
                            System.Threading.Thread.Sleep(60);
                            Array.Clear(a, 0, 65);
                            if (!HidD_GetFeature(h, a, 65))
                                break;
                            if (a[3] != 2 || a[4] != 2 || a[6] != 131)
                                continue;
                            if (a[1] == 160)
                                break;
                            if ((a[1] == 161 || a[1] == 162) && a[8] <= 100)
                            {
                                if (Mouse < 0 || path.Contains("pid_a869"))
                                {
                                    Mouse = a[8];
                                    Charging = a[7] != 0;
                                }

                                break;
                            }
                        }

                        continue;
                    }

                    using (var f = new FileStream(h, FileAccess.ReadWrite, 64, true))
                    {
                        q[0] = 33;
                        q[1] = 187;
                        q[2] = 11;
                        f.Write(q, 0, q.Length);
                        f.Flush();
                        for (int i = 0; i < 8; i++)
                        {
                            var t = f.ReadAsync(r, 0, r.Length);
                            if (!t.Wait(800) || t.Result < 4)
                                break;
                            if (r[0] == 33 && r[1] == 187 && r[2] == 11 && r[3] <= 100)
                            {
                                result = r[3];
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                dirty = true;
            }
        }

        return result;
    }

    // Standard HID Battery Strength (Generic Device Controls 06:20).
    // Unknown hardware receives only descriptor-declared GET_FEATURE reads.
    [DllImport("hid.dll")]
    static extern int HidP_GetSpecificValueCaps(int type, ushort page, ushort link, ushort usage, [Out] byte[] caps, ref ushort count, IntPtr p);
    [DllImport("hid.dll")]
    static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr p, byte[] report, int size);
    [DllImport("hid.dll")]
    static extern bool HidD_GetProductString(SafeFileHandle h, [Out] byte[] name, int length);
    class Meter
    {
        public string path, name, kind;
        public int min, max, size;
        public byte reportId;
        public ushort link;
    }

    static readonly System.Collections.Generic.List<Meter> meters = new System.Collections.Generic.List<Meter>();
    static void Inspect(string path, SafeFileHandle h, IntPtr p, ushort[] c)
    {
        if (c[4] < 2 || c[30] == 0)
            return;
        ushort count = 1;
        var v = new byte[72];
        if (HidP_GetSpecificValueCaps(2, 6, 0, 32, v, ref count, p) != 0x110000 || count != 1)
            return;
        int low = BitConverter.ToInt32(v, 40), high = BitConverter.ToInt32(v, 44);
        if (low < 0 || high <= low)
            return;
        byte[] label = new byte[256];
        string name = HidD_GetProductString(h, label, label.Length) ? Encoding.Unicode.GetString(label).TrimEnd('\0') : "HID";
        string kind = c[1] == 1 && c[0] == 6 ? "key" : c[1] == 1 && c[0] == 2 ? "mouse" : Devices.Kind(name);
        meters.Add(new Meter { path = path, name = name, kind = kind, min = low, max = high, size = c[4], reportId = v[2], link = BitConverter.ToUInt16(v, 6) });
    }

    public static void Standard(System.Collections.Generic.List<Reading> list)
    {
        foreach (var m in meters)
        {
            using (var h = CreateFileW(m.path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                IntPtr p;
                if (h.IsInvalid || !HidD_GetPreparsedData(h, out p))
                {
                    dirty = true;
                    continue;
                }

                try
                {
                    byte[] report = new byte[m.size];
                    report[0] = m.reportId;
                    uint value;
                    if (!HidD_GetFeature(h, report, m.size) || HidP_GetUsageValue(2, 6, m.link, 32, out value, p, report, m.size) != 0x110000)
                        continue;
                    if (value < m.min || value > m.max)
                        continue;
                    int pct = (int)Math.Round((value - m.min) * 100.0 / (m.max - m.min));
                    if (!list.Exists(d => d.Name == m.name))
                        list.Add(new Reading(m.name, m.kind, pct));
                }
                finally
                {
                    HidD_FreePreparsedData(p);
                }
            }
        }
    }
}
