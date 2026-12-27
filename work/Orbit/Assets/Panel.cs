using System;
using System.IO;
using System.Text;
using System.Linq;
using UnityEngine;

public partial class Universe
{
    Color aqua = new Color(.43f, .94f, .87f), muted = new Color(.76f, .82f, .91f), ink = new Color(.027f, .047f, .083f, .965f), gold = new Color(1, .764f, .45f), stroke = new Color(.19f, .24f, .32f);
    int y;
    float content;
    string page = "";
    System.Collections.Generic.List<Rect> occupied = new System.Collections.Generic.List<Rect>();
    System.Collections.Generic.Dictionary<int, GUIStyle> styles = new System.Collections.Generic.Dictionary<int, GUIStyle>();
    void Box(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    GUIStyle Style(int size, Color color, bool bold = false)
    {
        int key = size + (bold ? 100 : 0);
        if (!styles.TryGetValue(key, out var s))
        {
            s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0)
            };
            styles.Add(key, s);
        }

        s.normal.textColor = color;
        return s;
    }

    void Text(float x, float y, string txt, int size, Color c, float width = 338, bool bold = false)
    {
        GUI.Label(new Rect(x, y, width, size + 12), txt, Style(size, c, bold));
    }

    bool Btn(float x, float y, float w, string txt, bool accent = false)
    {
        Rect r = new Rect(x, y, w, 36);
        bool hover = r.Contains(Event.current.mousePosition);
        Box(x, y, w, 36, hover ? aqua : accent ? new Color(.065f, .267f, .295f) : new Color(.101f, .144f, .214f));
        if (accent)
            Box(x, y, 2, 36, aqua);
        Text(x + 12, y + 4, txt, 16, hover ? ink : Color.white, w - 20);
        return GUI.Button(r, "", GUIStyle.none);
    }

    void Line(string txt, Color col, int size = 16, bool bold = false)
    {
        if (txt == null)
            return;
        var st = Style(size, col, bold);
        int start = 0;
        do
        {
            int len = Math.Min(48, txt.Length - start);
            while (len > 1 && st.CalcSize(new GUIContent(txt.Substring(start, len))).x > 334)
                len--;
            if (start + len < txt.Length && len > 8)
            {
                int stop = txt.LastIndexOf(' ', start + len - 1, len);
                if (stop > start + len / 2)
                    len = stop - start + 1;
            }

            Text(0, y, txt.Substring(start, len), size, col, 337, bold);
            y += size + 11;
            start += len;
        }
        while (start < txt.Length);
    }

    void Title(string s)
    {
        y += 10;
        Box(0, y, 334, 1, stroke);
        y += 8;
        Line(s, aqua, 14, true);
        y += 4;
    }

    bool Row(string txt, bool a = false)
    {
        bool result = Btn(0, y, 334, txt, a);
        y += 41;
        return result;
    }

    void Pick(Star s)
    {
        if (selected != s)
        {
            if (active != "")
                status = "BLE • Pasif tarama";
            Send("CLOSE");
            active = "";
        }

        selected = s;
        service = moon = "";
        scenery = 0;
        notice = "";
        Bookmark(s == null ? Vector3.zero : Pos(s), s == null ? 10 : 1.45f);
    }

    void Enter(string key)
    {
        service = key;
        moon = "";
        Bookmark(Pos(selected), .383f);
    }

    void Satellite(string k)
    {
        moon = k;
        Bookmark(aim, .081f);
    }

    void Export(bool json)
    {
        try
        {
            string folder = Path.Combine(root, "Exports");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "Orbit-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + (json ? ".json" : ".csv"));
            var rows = selected.rows.ToArray();
            string q(string v) => "\"" + v.Replace("\"", "\"\"") + "\"";
            if (json)
                File.WriteAllText(file, "[" + string.Join(",", rows.Select(x => JsonUtility.ToJson(new Sample { utc = x[0], device = x[1], field = x[2], value = x[3] }))) + "]");
            else
                File.WriteAllLines(file, new[] { "utc,device,field,value" }.Concat(rows.Select(x => string.Join(",", x.Select(q)))), Encoding.UTF8);
            notice = "Kaydedildi  /  " + Path.GetFileName(file);
            System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + file + "\"");
        }
        catch (Exception)
        {
            notice = "Dosya açılamadı";
        }
    }

    [Serializable]
    class Sample
    {
        public string utc, device, field, value;
    }

    void Marker(Vector3 where, string label, Action click, Color color, bool priority = false)
    {
        var p = ToUI(where);
        if (p.x > W - 429 || p.x < 18 || p.y < 100 || p.y > H - 65)
            return;
        var hit = new Rect(p.x - 12, p.y - 12, 24, 24);
        if (occupied.Any(r => r.Overlaps(hit)))
            return;
        occupied.Add(hit);
        Box(p.x - 9, p.y - 9, 6, 2, color);
        Box(p.x - 9, p.y - 9, 2, 6, color);
        Box(p.x + 4, p.y + 8, 6, 2, color);
        Box(p.x + 8, p.y + 4, 2, 6, color);
        if (GUI.Button(hit, "", GUIStyle.none))
        {
            click();
            return;
        }

        if (!labels && !priority && !hit.Contains(Event.current.mousePosition))
            return;
        if (label.Length > 24)
            label = label.Substring(0, 21) + "…";
        float width = Style(15, color).CalcSize(new GUIContent(label)).x + 22;
        for (int j = 0; j < 6; j++)
        {
            float x = j % 2 == 0 ? p.x + 16 : p.x - width - 16;
            Rect r = new Rect(x, p.y - 15 + (j / 2 == 1 ? -32 : j / 2 == 2 ? 32 : 0), width, 30);
            if (r.x < 16 || r.xMax > W - 419 || r.y < 89 || r.yMax > H - 48 || occupied.Any(b => b.Overlaps(r)))
                continue;
            occupied.Add(r);
            Box(x, r.y, width, 30, ink);
            Box(x, r.y, 2, 30, color);
            Text(x + 10, r.y + 1, label, 15, color, width - 14);
            if (GUI.Button(r, "", GUIStyle.none))
                click();
            return;
        }
    }

    void LocateUmbra()
    {
        Vector3 local = Quaternion.Inverse(pose) * (rift - eye);
        Vector2 v = new Vector2(local.x, -local.y);
        if (v.sqrMagnitude < .00001f)
            v = Vector2.up;
        Vector2 p = ToUI(rift);
        bool hidden = Eclipsed();
        bool outside = local.z <= 0 || p.x < 30 || p.x > W - 442 || p.y < 106 || p.y > H - 84;
        if (!outside && !hidden)
        {
            if (scenery != 2 && labels)
                Marker(rift, "Umbra   [B]", () => Landmark(2), gold, true);
            return;
        }

        Vector2 ctr = new Vector2((W - 413) * .5f, H * .5f);
        if (outside)
        {
            float limit = Mathf.Min((ctr.x - 124) / Mathf.Max(.001f, Mathf.Abs(v.x)), (ctr.y - 114) / Mathf.Max(.001f, Mathf.Abs(v.y)));
            p = ctr + v * limit;
        }

        p.x = Mathf.Clamp(p.x, 125, W - 545);
        p.y = Mathf.Clamp(p.y, 111, H - 95);
        var r = new Rect(p.x - 105, p.y - 18, 210, 36);
        occupied.Add(r);
        Box(r.x, r.y, r.width, r.height, ink);
        Box(r.x, r.y, 3, 36, gold);
        string way = local.z <= 0 ? "arkada" : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? "sağda" : "solda") : (v.y > 0 ? "aşağıda" : "yukarıda");
        Text(r.x + 12, r.y + 4, "B   /   Umbra   ·   " + (hidden ? "örtülü" : way), 15, gold, 195, true);
        if (GUI.Button(r, "", GUIStyle.none))
            Landmark(2);
    }

    void Annotations()
    {
        occupied.Clear();
        LocateUmbra();
        if (scenery != 0)
        { /* Close-up keeps the object's surface unobstructed. */
        }
        else if (selected != null)
        {
            if (moon != "" && planets.TryGetValue(moon, out var sat))
                Marker(sat, Star.Title(moon), () => Satellite(moon), gold, true);
            if (service != "" && planets.TryGetValue(service, out var pl))
                Marker(pl, Star.Title(service), () => Enter(service), aqua, true);
            Marker(Pos(selected), selected.label, () => Pick(selected), Color.white, true);
            foreach (var pair in planets)
                if (pair.Key != service && pair.Key != moon)
                    Marker(pair.Value, Star.Title(pair.Key), () =>
                    {
                        if (selected.data.ContainsKey(pair.Key))
                            Enter(pair.Key);
                        else
                            Satellite(pair.Key);
                    }, aqua);
        }
        else
        {
            Marker(giant, "Aurelia", () => Landmark(1), gold);
            foreach (var pair in points)
                Marker(pair.Value, pair.Key.label, () => Pick(pair.Key), pair.Key.live ? aqua : muted);
            if (category == "" && orbit > 5)
                foreach (string cat in atlas.stars.Values.Select(x => x.category).Distinct())
                    Marker(Hub(cat), cat, () => Galaxy(cat), Color.white);
        }

        var ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && ev.mousePosition.x < W - 422 && ev.mousePosition.y > 95 && ev.mousePosition.y < H - 61)
        {
            if (selected != null)
            {
                foreach (var item in planets)
                {
                    bool planet = selected.data.ContainsKey(item.Key);
                    if (Hit(item.Value, planet ? .048f : .012f))
                    {
                        if (planet)
                            Enter(item.Key);
                        else
                            Satellite(item.Key);
                        ev.Use();
                        return;
                    }
                }
            }

            foreach (var item in points)
                if (Hit(item.Value, .044f))
                {
                    Pick(item.Key);
                    ev.Use();
                    return;
                }

            if (!Eclipsed() && Hit(rift, .59f))
            {
                Landmark(2);
                ev.Use();
            }
            else if (Hit(giant, 2.01f) || HitRings())
            {
                Landmark(1);
                ev.Use();
            }
        }
    }

    void Slider(string label, string key, ref float value, float min, float max)
    {
        Line(label + "     %" + (value * 100).ToString("0"), muted);
        float next = GUI.HorizontalSlider(new Rect(2, y + 6, 326, 20), value, min, max);
        y += 36;
        if (next != value)
        {
            value = next;
            PlayerPrefs.SetFloat(key, value);
        }
    }

    void Options()
    {
        Line("Görüntü ve kamera", Color.white, 22, true);
        Line($"Ölçek %{scale * 100:0}     /     {1 / avg:0} FPS", aqua);
        if (Row(adaptive ? "Kalite     ·     Adaptif Ultra" : "Kalite     ·     Tam çözünürlük"))
        {
            adaptive = !adaptive;
            PlayerPrefs.SetInt("auto", adaptive ? 1 : 0);
        }

        if (Row(labels ? "Etiketler     ·     Açık" : "Etiketler     ·     Sade"))
        {
            labels = !labels;
            PlayerPrefs.SetInt("labels", labels ? 1 : 0);
        }

        Line("Kamera hassasiyeti     " + sensitivity.ToString("0.0"), muted);
        float newSpeed = GUI.HorizontalSlider(new Rect(2, y + 6, 326, 20), sensitivity, .25f, 2.5f);
        y += 36;
        if (newSpeed != sensitivity)
        {
            sensitivity = newSpeed;
            PlayerPrefs.SetFloat("speed", newSpeed);
        }

        Line("Yörünge hızı     " + clockRate.ToString("0.0") + "×", muted);
        float newRate = GUI.HorizontalSlider(new Rect(2, y + 6, 326, 20), clockRate, 0, 2);
        y += 36;
        if (newRate != clockRate)
        {
            clockRate = newRate;
            PlayerPrefs.SetFloat("rate", clockRate);
        }

        Title("GRAFİKLER");
        if (Row(ssr ? "Ekran yansımaları   ·   Açık" : "Ekran yansımaları   ·   Kapalı"))
        {
            ssr = !ssr;
            PlayerPrefs.SetInt("ssr", ssr ? 1 : 0);
        }

        Slider("Nebula yoğunluğu", "fog", ref vapor, 0, 1.8f);
        Slider("Yıldız tozu", "density", ref density, 0, 1.5f);
        Title("YEREL VERİLER");
        if (Row("Kayıt klasörünü aç"))
            System.Diagnostics.Process.Start("explorer.exe", "\"" + root + "\"");
        if (Row(erase ? "Onayla   /   V2 haritasını temizle" : "Keşif geçmişini temizle"))
        {
            if (erase)
            {
                Home();
                atlas.Clear();
                settings = false;
            }
            else
            {
                Cancel();
                erase = true;
                deadline = Time.realtimeSinceStartup + 8;
            }
        }

        if (erase && Row("Vazgeç"))
            Cancel();
        if (Row("Geri"))
        {
            settings = false;
            Cancel();
        }

        if (Row("Uygulamayı kapat"))
            Application.Quit();
    }

    void DirectoryView()
    {
        var entries = atlas.stars.Values.Where(s => category == "" || s.category == category).OrderByDescending(s => s.live).ToArray();
        Line(category == "" ? "Galaksiler" : category, Color.white, 24, true);
        Line(entries.Length + " sistem    /    " + entries.Count(s => s.live) + " canlı    /    " + entries.Count(s => !s.live) + " sönük", muted);
        y += 8;
        if (category != "")
        {
            if (Row("‹    Tüm galaksiler"))
                Home();
        }
        else
            foreach (var g in entries.GroupBy(s => s.category))
            {
                if (Row(g.Key + "     /     " + g.Count(), true))
                {
                    Galaxy(g.Key);
                    break;
                }
            }

        Title("YILDIZ SİSTEMLERİ");
        if (entries.Length == 0)
            Line("BLE yayınları bekleniyor…", muted);
        foreach (var s in entries)
        {
            string label = s.label.Length > 20 ? s.label.Substring(0, 19) + "…" : s.label;
            if (Row((s.live ? s.rss.Last() + " dBm" : "Sönük") + "     /     " + label))
            {
                Pick(s);
                break;
            }
        }

        Title("GÖK CİSİMLERİ");
        if (Row("Aurelia     /     Halkalı gezegen"))
            Landmark(1);
        if (Row("Umbra     /     Kara delik"))
            Landmark(2);
    }

    void Detail(Star s)
    {
        if (Row(service == "" ? "‹    Galaksiler" : moon == "" ? "‹    Yıldız sistemi" : "‹    Servis gezegeni"))
        {
            if (moon != "")
                Enter(service);
            else if (service != "")
                Pick(s);
            else
                Home();
            return;
        }

        Line(s.label, Color.white, 22, true);
        Line(s.category + "   /   " + (s.live ? "CANLI" : "SÖNÜK"), aqua);
        if (s.source != "")
            Line("Sınıflandırma   ·   " + s.source, muted, 14);
        if (s.company != "")
            Line(s.company, muted, 15);
        if (s.appearance != "")
            Line(s.appearance, muted, 15);
        Line("Son yayın   " + s.seen, muted, 14);
        if (s.rss.Count > 0)
        {
            Line((s.live ? "" : "Son ölçüm   ") + s.rss.Last() + " dBm" + (s.power == "" ? "" : "     TX " + s.power), Color.white, 19);
            Box(0, y, 334, 55, new Color(.06f, .1f, .16f));
            int i = 0;
            foreach (var value in s.rss)
            {
                float h = Mathf.InverseLerp(-105, -20, value) * 50;
                Box(4 + 3.62f * i++, y + 52 - h, 2, h, aqua);
            }

            y += 64;
        }

        if (active == s.id)
        {
            if (Row("Analizi durdur"))
            {
                Send("CLOSE");
                active = "";
                status = "BLE • Pasif tarama";
            }
        }
        else if (s.address != "42" && s.live)
        {
            if (Row(pending == s.id ? "Cihaz bana ait    /    Bağlan" : "Derin Analiz", true))
            {
                if (pending == s.id)
                {
                    Cancel();
                    active = s.id;
                    Send("READ|" + s.address + "|" + s.type);
                }
                else
                {
                    Cancel();
                    pending = s.id;
                    deadline = Time.realtimeSinceStartup + 8;
                }
            }

            if (pending == s.id && Row("Vazgeç"))
                Cancel();
        }

        if (Row(advanced ? "Basit görünüm" : "Gelişmiş görünüm"))
        {
            advanced = !advanced;
            Cancel();
            scroll = Vector2.zero;
        }

        Title("SERVİSLER    /    " + s.data.Count);
        if (s.data.Count == 0)
            Line(s.address == null ? "Bu oturumda henüz yayın alınmadı." : "Yayında servis kimliği yok.", muted);
        foreach (var u in s.data.Keys.OrderByDescending(x => x == service))
        {
            var title = Star.Title(u);
            if (title.Length > 23)
                title = title.Substring(0, 18) + "…";
            if (Row(title + "    ·    " + (s.gatt.Contains(u) ? "GATT" : "Yayın"), service == u))
                Enter(u);
            if (service != u)
                continue;
            if (advanced || Star.Title(u).Length > 24)
                Line(u, muted, 14);
            if (s.payloads.TryGetValue(u, out var bytes) && bytes != "")
            {
                Line("Servis verisi   /   HEX", gold, 14);
                Line(bytes, muted, 15);
            }

            if (s.data[u].Count == 0)
                Line("Okunmuş özellik yok. Yayın bilgisi bağlantısız görüntülenir.", muted, 14);
            foreach (var kv in s.data[u].OrderByDescending(x => x.Key == moon))
            {
                if (Row("Uydu    /    " + Star.Title(kv.Key), moon == kv.Key))
                    Satellite(kv.Key);
                if (advanced || Star.Title(kv.Key).Length > 24)
                    Line(kv.Key, muted, 14);
                string val = kv.Value;
                string measure = AirPacket.Measurement(kv.Key, val.Split(' ')[0]);
                if (measure != "")
                    Line(measure, aqua, 19);
                if (advanced || moon == kv.Key)
                    Line(val, Color.white, 15);
                if (moon == kv.Key)
                {
                    var vs = s.rows.Where(z => z[2] == kv.Key).Reverse().Take(88).Reverse().Select(z => AirPacket.Bytes(z[3])).Where(b => b.Length > 0).ToArray();
                    if (vs.Length > 1)
                    {
                        Line("Örnekler    /    İlk bayt (0–255)", muted, 14);
                        Box(0, y, 334, 46, ink);
                        for (int j = 0; j < vs.Length; j++)
                        {
                            float bh = 1 + vs[j][0] * .16f;
                            Box(2 + j * 3.7f, y + 43 - bh, 2, bh, aqua);
                        }

                        y += 48;
                    }
                }
            }
        }

        if (!advanced)
            return;
        Title("YAYIN ALANLARI    /    HEX");
        if (s.raw != "")
            foreach (string field in s.raw.Split(' '))
                Line(field, muted, 15);
        if (Btn(0, y, 161, "CSV aktar"))
            Export(false);
        if (Btn(169, y, 165, "JSON aktar"))
            Export(true);
        y += 42;
        if (notice != "")
            Line(notice, aqua, 14);
        Title("ÖLÇÜM GEÇMİŞİ    /    UTC");
        foreach (var r in s.rows.Reverse().Take(60))
        {
            Line(r[0].Substring(11, 8) + "    " + Star.Title(r[2]), aqua, 14);
            Line(r[3], muted, 15);
            y += 5;
        }
    }

    void OnGUI()
    {
        gui++;
        if (!screen || paused)
            return;
        GUI.DrawTexture(new Rect(0, 0, W, H), screen);
        if (!explore)
            return;
        Box(22, 22, 316, 62, ink);
        Box(22, 22, 3, 62, aqua);
        Text(39, 27, "BLUETOOTH  /  UNIVERSE    03", 17, Color.white, 290, true);
        Text(39, 52, (atlas.ok ? status : "Veritabanı hatası") + "   ·   " + atlas.stars.Values.Count(s => s.live) + " canlı", 14, aqua, 288);
        if (Btn(352, 35, 88, "Harita"))
        {
            Home();
            settings = false;
        }

        if (Btn(448, 35, 95, "Ayarlar"))
        {
            settings = !settings;
            Cancel();
            scroll = Vector2.zero;
        }

        if (Btn(551, 35, 141, preview ? "Kapat    Esc" : "Masaüstü   Esc"))
        {
            if (preview)
                Application.Quit();
            else
                Send("ESC");
        }

        if (!settings)
            Annotations();
        if (!settings && W >= 1220 && Btn(702, 35, 151, "B   /   Umbra", scenery == 2))
            Landmark(2);
        Box(22, H - 56, Mathf.Min(W - 460, 804), 36, ink);
        Text(34, H - 52, (freeFlight ? "UÇUŞ" : pairView ? "İKİLİ" : "YÖRÜNGE") + "    /    B   Umbra     R   İkili görünüm     Sağ tuş   Dön     F   Uçuş     WASD + Q E   Hareket", 15, muted, W - 482);
        int x = W - 408;
        Box(x, 22, 386, H - 44, ink);
        Box(x, 22, 386, 2, aqua);
        Text(x + 18, 34, settings ? "TERCİHLER" : "BLACKBOX     /     " + (scenery > 0 ? "GÖZLEMEVİ" : selected == null ? "ATLAS" : "SİSTEM"), 16, aqua, 348, true);
        string pg = settings ? "settings" : scenery + "-" + selected?.id + "-" + category + "-" + advanced + "-" + service + "-" + moon;
        if (page != pg)
        {
            page = pg;
            content = 0;
            scroll = Vector2.zero;
        }

        float height = H - 106;
        scroll = GUI.BeginScrollView(new Rect(x + 17, 72, 358, height), scroll, new Rect(0, 0, 336, Mathf.Max(height - 1, content)), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        y = 0;
        if (hotBusy)
            Line("Kısayol kullanımda. Sistem tepsisini kullan.", gold, 14);
        if (settings)
            Options();
        else if (scenery != 0)
        {
            bool big = scenery == 1;
            Line(big ? "Aurelia" : "Umbra", Color.white, 26, true);
            Line(big ? "Halkalı gaz devi" : "Kara delik", gold, 17);
            Line("Görsel simülasyon   /   BLE kaydı yok", muted, 15);
            Title("GÖZLEM");
            Line(big ? "Sağ tuşla yörüngede dön. B ile kamerayı doğrudan Umbra’ya taşıyabilirsin." : "Diski yandan ve üstten görmek için sağ tuşla dön. B ilk bakış açısına geri getirir.", muted);
            y += 12;
            if (Row(big ? "Umbra’ya git" : "Aurelia’ya git", true))
                Landmark(big ? 2 : 1);
            if (Row("İkili görünüm    /    R"))
                Home();
        }
        else if (selected == null)
            DirectoryView();
        else
            Detail(selected);
        content = y + 4;
        GUI.EndScrollView();
    }
}
