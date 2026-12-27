using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Globalization;

public class AirPacket
{
    public const string Base = "-0000-1000-8000-00805f9b34fb";
    public readonly HashSet<string> services = new HashSet<string>();
    public readonly Dictionary<string, string> payloads = new Dictionary<string, string>();
    public string company = "", appearance = "", name = "", power = "", kind = "", evidence = "";
    public int weight, bad;
    public void Suggest(string category, int score, string why)
    {
        if (score > weight)
        {
            weight = score;
            kind = category;
            evidence = why;
        }
    }

    public static string Company(int n)
    {
        string label = n switch
        {
            6 => "Microsoft",
            76 => "Apple",
            117 => "Samsung",
            224 => "Google",
            89 => "Nordic Semiconductor",
            343 => "Xiaomi",
            _ => "Şirket kodu"
        };
        return label + "  ·  0x" + n.ToString("X4");
    }

    static string Clean(string s) => new string (s.Where(c => !char.IsControl(c) && c != '<' && c != '>').Take(48).ToArray()).Trim();
    public static byte[] Bytes(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length % 2 != 0 || hex.Length > 8192)
            return Array.Empty<byte>();
        byte[] b = new byte[hex.Length / 2];
        for (int i = 0; i < b.Length; i++)
            if (!byte.TryParse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b[i]))
                return Array.Empty<byte>();
        return b;
    }

    static string ReadId(byte[] b, int i, int width)
    {
        var raw = string.Concat(b.Skip(i).Take(width).Reverse().Select(x => x.ToString("x2")));
        return width == 16 ? Guid.ParseExact(raw, "N").ToString() : raw.PadLeft(8, '0') + Base;
    }

    void Field(int type, byte[] b)
    {
        bool serviceData = type == 0x16 || type == 0x20 || type == 0x21;
        int size = type switch
        {
            2 or 3 or 0x16 => 2,
            4 or 5 or 0x20 => 4,
            6 or 7 or 0x21 => 16,
            _ => 0
        };
        if (size != 0)
        {
            if (b.Length < size || (!serviceData && b.Length % size != 0))
            {
                bad++;
                return;
            }

            for (int i = 0; i + size <= b.Length; i += size)
            {
                string uid = ReadId(b, i, size);
                services.Add(uid);
                if (serviceData)
                {
                    payloads[uid] = BitConverter.ToString(b.Skip(size).ToArray()).Replace("-", "");
                    break;
                }
            }

            return;
        }

        if (b.Length == 0)
        {
            bad++;
            return;
        }

        if (type == 8 || type == 9)
        {
            if (type == 9 || name == "")
                name = Clean(Encoding.UTF8.GetString(b));
        }

        if (type == 10)
            power = unchecked((sbyte)b[0]) + " dBm";
        if (type != 0x19 && type != 255)
            return;
        if (b.Length < 2)
        {
            bad++;
            return;
        }

        int n = b[0] + 256 * b[1];
        if (type == 255)
        {
            company = Company(n);
            Suggest("Üretici yayını", 10, "Şirket kodu");
            return;
        }

        string cat = (n >> 6) switch
        {
            1 => "Telefon",
            2 => "Bilgisayar",
            3 or 12 or 13 or 14 => "Giyilebilir",
            15 => "Kontrol",
            10 or 11 or 18 => "Sensör",
            _ => ""
        };
        appearance = (cat == "" ? "Görünüm" : cat) + "  ·  0x" + n.ToString("X4");
        if (cat != "")
            Suggest(cat, 95, "BLE görünüm kodu");
    }

    public static AirPacket Read(string raw, string list, string name)
    {
        var a = new AirPacket
        {
            name = Clean(name)
        };
        foreach (var item in list.Split(','))
            if (Guid.TryParse(item, out var id))
                a.services.Add(id.ToString());
        foreach (var field in raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (field.Length < 3 || field[2] != ':' || !byte.TryParse(field.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var type))
            {
                a.bad++;
                continue;
            }

            a.Field(type, Bytes(field.Substring(3)));
        }

        foreach (var u in a.services)
        {
            var k = Category(u);
            if (k != "")
                a.Suggest(k, 85, "Servis " + u.Substring(4, 4).ToUpperInvariant());
            else if (u == "0000fcf1" + Base || u == "0000fe2c" + Base || u == "0000feaa" + Base)
                a.Suggest("Google servisleri", 42, "Servis kimliği");
            else
                a.Suggest("Servis yayını", 28, "Yayın UUID’si");
        }

        string s = a.name.ToLowerInvariant();
        if (s.Contains("watch") || s.Contains("band"))
            a.Suggest("Giyilebilir", 60, "Ad tahmini");
        if (s.Contains("buds") || s.Contains("headphone") || s.Contains("speaker") || s.Contains("airpods"))
            a.Suggest("Ses", 60, "Ad tahmini");
        if (s.Contains("mouse") || s.Contains("keyboard") || s.Contains("gamepad"))
            a.Suggest("Kontrol", 60, "Ad tahmini");
        if (s.Contains("iphone") || s.Contains("phone"))
            a.Suggest("Telefon", 55, "Ad tahmini");
        return a;
    }

    public static string Category(string u)
    {
        if (u.Length != 36 || !u.StartsWith("0000") || !u.EndsWith(Base))
            return "";
        return u.Substring(4, 4) switch
        {
            "180d" or "1814" or "1816" => "Giyilebilir",
            "1812" => "Kontrol",
            "181a" or "1809" => "Sensör",
            "184e" or "1850" or "1844" => "Ses",
            _ => ""
        };
    }

    public static string Measurement(string u, string raw)
    {
        byte[] b = Bytes(raw);
        if (b.Length == 0 || !u.StartsWith("0000") || !u.EndsWith(Base))
            return "";
        int lo = b.Length >= 2 ? b[0] + 256 * b[1] : 0;
        switch (u.Substring(4, 4))
        {
            case "2a19":
                return b.Length == 1 && b[0] <= 100 ? "Pil  %" + b[0] : "";
            case "2a37":
                if (b.Length < 2)
                    return "";
                return (b[0] & 1) == 0 ? b[1] + " bpm" : b.Length >= 3 ? (b[1] + b[2] * 256) + " bpm" : "";
            case "2a6e":
                return b.Length == 2 && lo != 32768 ? ((short)lo * .01).ToString("0.00") + " °C" : "";
            case "2a6f":
                return b.Length == 2 && lo <= 10000 ? "Nem  %" + (lo * .01).ToString("0.00") : "";
            case "2a29":
            case "2a24":
            case "2a00":
            case "2a26":
                return Clean(Encoding.UTF8.GetString(b));
            default:
                return "";
        }
    }
}
