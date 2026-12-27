using System;

class Verify
{
    static int n;
    static void Check(bool ok)
    {
        if (!ok)
            throw new Exception("test " + (n + 1));
        n++;
    }

    static void Main()
    {
        var g = AirPacket.Read("01:02 16:F1FC04FF", "", "");
        Check(g.services.Contains("0000fcf1" + AirPacket.Base));
        Check(g.payloads["0000fcf1" + AirPacket.Base] == "04FF");
        Check(g.kind == "Google servisleri");
        var p = AirPacket.Read("02:0D180F18 05:78563412 07:FFEEDDCCBBAA99887766554433221100 19:C000 0A:F1 FF:4C00 09:5761746368", "0000180d" + AirPacket.Base, "");
        Check(p.services.Count == 4);
        Check(p.services.Contains("00112233-4455-6677-8899-aabbccddeeff"));
        Check(p.kind == "Giyilebilir");
        Check(p.name == "Watch");
        Check(p.power == "-15 dBm");
        Check(p.company.Contains("Apple"));
        var y = AirPacket.Read("20:78563412FF 21:FFEEDDCCBBAA99887766554433221100FF", "", "");
        Check(y.payloads.Count == 2);
        Check(y.payloads["12345678" + AirPacket.Base] == "FF");
        Check(AirPacket.Read("16:FF 21:11 19:A FF:00", "", "").bad == 4);
        Check(AirPacket.Measurement("00002a19" + AirPacket.Base, "52") == "Pil  %82");
        Check(AirPacket.Measurement("00002a37" + AirPacket.Base, "010101") == "257 bpm");
        Check(AirPacket.Measurement("00002a6e" + AirPacket.Base, "9CFF").StartsWith("-1"));
        Check(AirPacket.Measurement("00002a19" + AirPacket.Base, "FF") == "");
        Console.WriteLine("BLE checks: " + n);
    }
}
