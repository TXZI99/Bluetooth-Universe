using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;
using System.Text;
using UnityEngine;

public class Star
{
    public string id, address, type = "Public", name = "", raw = "", category = "Bilinmeyenler", seen = "";
    public int seed, confidence;
    public string source = "", company = "", appearance = "", power = "";
    public Dictionary<string, string> payloads = new Dictionary<string, string>();
    public HashSet<string> gatt = new HashSet<string>();
    public void Decode(AirPacket a)
    {
        if (a.name != "")
            name = a.name;
        if (a.company != "")
            company = a.company;
        if (a.power != "")
            power = a.power;
        if (a.appearance != "")
            appearance = a.appearance;
        if (a.weight > confidence)
        {
            category = a.kind;
            confidence = a.weight;
            source = a.evidence;
        }

        foreach (var u in a.services)
            Service(u);
        foreach (var kv in a.payloads)
            payloads[kv.Key] = kv.Value;
    }

    public float last = -1000;
    public bool live => Time.realtimeSinceStartup - last < 35;
    public string label => name.Length > 0 ? name : "BLE " + id.Substring(0, 6);

    public Queue<int> rss = new Queue<int>();
    public Dictionary<string, Dictionary<string, string>> data = new Dictionary<string, Dictionary<string, string>>();
    public Queue<string[]> rows = new Queue<string[]>();
    public void Log(string key, string value)
    {
        rows.Enqueue(new[] { DateTime.UtcNow.ToString("o"), id, key, value });
        while (rows.Count > 480)
            rows.Dequeue();
    }

    public void Service(string uuid)
    {
        if (!data.ContainsKey(uuid))
            data[uuid] = new Dictionary<string, string>();
        var cat = AirPacket.Category(uuid);
        if (cat != "" && confidence < 85)
        {
            category = cat;
            confidence = 85;
            source = "Servis kimliği";
        }
    }

    public static string Title(string guid)
    {
        if (guid.Length != 36 || !guid.EndsWith(AirPacket.Base))
            return guid;
        if (!guid.StartsWith("0000"))
            return "0x" + guid.Substring(0, 8).ToUpperInvariant();
        string code = guid.Substring(4, 4);
        switch (code)
        {
            case "fcf1":
                return "Google • FCF1";
            case "feaa":
                return "Eddystone • FEAA";
            case "fe2c":
                return "Fast Pair • FE2C";
            case "2a6e":
                return "Sıcaklık";
            case "2a6f":
                return "Nem";
            case "2a26":
                return "Firmware";
            case "1800":
                return "Erişim";
            case "1801":
                return "GATT";
            case "180a":
                return "Cihaz bilgisi";
            case "180d":
                return "Nabız";
            case "180f":
                return "Pil";
            case "1812":
                return "HID";
            case "181a":
                return "Çevre";
            case "2a19":
                return "Pil seviyesi";
            case "2a37":
                return "Nabız ölçümü";
            case "2a29":
                return "Üretici";
            case "2a24":
                return "Model";
            case "2a00":
                return "Ad";
            default:
                return "0x" + code.ToUpperInvariant();
        }
    }
}

public class Atlas : IDisposable
{
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    static extern int sqlite3_open16(string path, out IntPtr db);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr cb, IntPtr ctx, IntPtr error);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int size, out IntPtr stmt, IntPtr tail);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_text16(IntPtr stmt, int index);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);
    IntPtr db;
    public Dictionary<string, Star> stars = new Dictionary<string, Star>();
    public bool ok = true;
    static byte[] Sql(string s) => Encoding.UTF8.GetBytes(s + "\0");
    void Exec(string sql)
    {
        if (sqlite3_exec(db, Sql(sql), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) != 0)
            ok = false;
    }

    public Atlas(string path)
    {
        if (sqlite3_open16(path, out db) != 0)
        {
            ok = false;
            return;
        }

        Exec("CREATE TABLE IF NOT EXISTS stars(id TEXT PRIMARY KEY,cat TEXT,seed INTEGER,seen TEXT)");
        IntPtr st;
        if (sqlite3_prepare_v2(db, Sql("select * from stars order by seed"), -1, out st, IntPtr.Zero) != 0)
        {
            ok = false;
            return;
        }

        string Col(int n) => Marshal.PtrToStringUni(sqlite3_column_text16(st, n));
        while (sqlite3_step(st) == 100)
        {
            Star s = new Star
            {
                id = Col(0),
                category = Col(1),
                seed = int.Parse(Col(2)),
                seen = Col(3)
            };
            stars[s.id] = s;
        }

        sqlite3_finalize(st);
    }

    public void Save()
    {
        if (!ok)
            return;
        Exec("BEGIN");
        foreach (var s in stars.Values.Where(x => x.address != null))
            Exec($"INSERT OR REPLACE INTO stars VALUES('{s.id}','{s.category}',{s.seed},'{s.seen}')");
        Exec("COMMIT");
    }

    public void Clear()
    {
        Exec("DELETE FROM stars");
        stars.Clear();
    }

    public void Dispose()
    {
        Save();
        sqlite3_close(db);
    }
}
