using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

class Reading
{
    public string Name, Kind;
    public int Level;
    public bool Charging;
    public string Percent
    {
        get
        {
            return Level < 0 ? "—" : Level + "%";
        }
    }

    public string Label
    {
        get
        {
            return Name + " • " + Percent + (Charging ? " · зарядка" : "");
        }
    }

    public Reading(string name, string kind, int level, bool charging = false)
    {
        Name = name;
        Kind = kind;
        Level = level;
        Charging = charging;
    }
}

static class Devices
{
    [StructLayout(LayoutKind.Sequential)]
    struct Key
    {
        public Guid guid;
        public uint id;
        public Key(string g, uint i)
        {
            guid = new Guid(g);
            id = i;
        }
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_List_SizeW(out int length, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] ids, int size, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_DevNode_PropertyW(uint node, ref Key key, out uint type, [Out] byte[] bytes, ref int length, uint flags);
    const string Device = "a45c254e-df1c-4efd-8020-67d146a850e0";
    static readonly Key friendly = new Key(Device, 14), description = new Key(Device, 2), category = new Key(Device, 9), container = new Key("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2), bluetooth = new Key("104ea319-6ee2-4701-bd47-8ddbf425bbe5", 2), battery = new Key("49cd1f76-5626-4b17-a4e8-18b4aa1a2213", 10);
    // Single polling worker. Cache node IDs, never battery values.
    static readonly byte[] data = new byte[2048];
    static readonly List<uint> nodes = new List<uint>();
    static int cycles;
    static int Get(uint node, Key key)
    {
        int n = data.Length;
        uint type;
        return CM_Get_DevNode_PropertyW(node, ref key, out type, data, ref n, 0) == 0 ? n : 0;
    }

    static string Text(uint node, Key key)
    {
        int n = Get(node, key);
        return n > 0 ? Encoding.Unicode.GetString(data, 0, n).TrimEnd('\0') : "";
    }

    static int Level(uint node, Key key)
    {
        int n = Get(node, key);
        int v = n == 1 ? data[0] : n == 2 ? BitConverter.ToUInt16(data, 0) : n == 4 ? BitConverter.ToInt32(data, 0) : -1;
        return v >= 0 && v <= 100 ? v : -1;
    }

    static string Group(uint node)
    {
        if (Get(node, container) == 16)
        {
            string id = BitConverter.ToString(data, 0, 16);
            if (id != "00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00" && id != "00-00-00-00-00-00-00-00-FF-FF-FF-FF-FF-FF-FF-FF")
                return id;
        }

        return node.ToString();
    }

    public static string Kind(string text)
    {
        text = text.ToLowerInvariant();
        if (text.Contains("keyboard") || text.Contains("клавиат") || text.Contains("keychron"))
            return "key";
        if (text.Contains("mouse") || text.Contains("мыш") || text.Contains("trackball"))
            return "mouse";
        if (text.Contains("head") || text.Contains("науш") || text.Contains("гарнит") || text.Contains("audio") || text.Contains("buds") || text.Contains("airpods") || text.Contains("hands-free") || text.Contains("earphone"))
            return "audio";
        return "battery";
    }

    static void Scan()
    {
        int length;
        if (CM_Get_Device_ID_List_SizeW(out length, null, 0x100) != 0 || length <= 0)
            return;
        var ids = new char[length];
        if (CM_Get_Device_ID_ListW(null, ids, length, 0x100) != 0)
            return;
        nodes.Clear();
        foreach (var id in new string (ids).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string s = id.ToUpperInvariant();
            if (!(s.StartsWith("BTH") || s.StartsWith("HID\\") || s.StartsWith("USB\\") || s.StartsWith("SWD\\MMDEVAPI")))
                continue;
            uint node;
            if (CM_Locate_DevNodeW(out node, id, 0) == 0)
                nodes.Add(node);
        }
    }

    public static List<Reading> Read()
    {
        bool scan = Hid.dirty || cycles++ % 8 == 0;
        if (scan)
        {
            Hid.dirty = true;
            Scan();
        }

        int headset = Hid.Read();
        var list = new List<Reading>();
        if (Hid.HasMouse)
            list.Add(new Reading("WLMouse Beast X Mini Pro", "mouse", Hid.Mouse, Hid.Charging));
        if (Hid.HasHeadset)
            list.Add(new Reading("HyperX Cloud Alpha Wireless", "audio", headset));
        var group = new Dictionary<string, Reading>();
        foreach (uint node in nodes)
        {
            int value = Level(node, bluetooth);
            if (value < 0)
                value = Level(node, battery);
            if (value < 0)
                continue;
            string name = Text(node, friendly);
            if (name == "")
                name = Text(node, description);
            if (name == "")
                name = "Device";
            string id = Group(node);
            if (group.ContainsKey(id))
                continue;
            group.Add(id, new Reading(name, Kind(name), value));
        }

        if (group.Count > 0)
            foreach (uint node in nodes)
            {
                Reading d;
                if (!group.TryGetValue(Group(node), out d))
                    continue;
                string cls = Text(node, category);
                if (cls == "Mouse")
                    d.Kind = "mouse";
                else if (cls == "Keyboard" && d.Kind == "battery")
                    d.Kind = "key";
                else if ((cls == "MEDIA" || cls == "AudioEndpoint") && d.Kind == "battery")
                    d.Kind = "audio";
                if (cls == "Bluetooth" && Text(node, friendly) != "")
                    d.Name = Text(node, friendly);
            }

        Hid.Standard(list);
        var direct = list.ToArray();
        foreach (var d in group.Values)
        {
            if (Array.Exists(direct, x => x.Name.Equals(d.Name, StringComparison.OrdinalIgnoreCase) && x.Level >= 0))
                continue;
            list.Add(d);
        }

        return list;
    }
}
