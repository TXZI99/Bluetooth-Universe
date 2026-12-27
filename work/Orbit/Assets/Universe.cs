using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using UnityEngine;
using System.Runtime.InteropServices;
using Proc = System.Diagnostics.Process;

public partial class Universe : MonoBehaviour
{
    [DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")]
    static extern IntPtr FindWindow(string c, string t);
    Atlas atlas;
    Proc host;
    ConcurrentQueue<string> inbox = new ConcurrentQueue<string>();
    ComputeShader gpu;
    RenderTexture scene, screen;
    bool explore, paused, settings, advanced, preview, smoke;
    string status = "BLE başlatılıyor", category = "", service = "", moon = "", active = "", notice = "";
    Star selected;
    float scale = .84f, avg = .016f, clock, nextAdjust, nextSave;
    Vector2 scroll;
    Vector4[] bodies = new Vector4[48];
    int count;
    Dictionary<Star, Vector3> points = new Dictionary<Star, Vector3>();
    Dictionary<string, Vector3> planets = new Dictionary<string, Vector3>();
    string root, salt;
    int W => Screen.width;

    int H => Screen.height;

    void Start()
    {
        pose = Quaternion.identity;
        lens = gameObject.AddComponent<Camera>();
        lens.enabled = false;
        lens.fieldOfView = 53.1301f;
        lens.nearClipPlane = .001f;
        lens.farClipPlane = 300;
        QualitySettings.vSyncCount = 0;
        Application.runInBackground = true;
        var args = Environment.GetCommandLineArgs();
        desk = args.Contains("-deskcheck");
        tour = args.Contains("-tour");
        smoke = desk || tour || args.Contains("-smoke");
        preview = !desk && (smoke || args.Contains("-preview"));
        startTime = Time.realtimeSinceStartup;
        root = Application.persistentDataPath;
        if (smoke)
            root = Path.Combine(Application.temporaryCachePath, "OrbitTestV3");
        Directory.CreateDirectory(root);
        string legacy = Path.GetFullPath(Path.Combine(root, "../Bluetooth Universe V2"));
        if (!File.Exists(Path.Combine(legacy, "map.db")))
            legacy = Path.GetFullPath(Path.Combine(root, "../Bluetooth Universe"));
        if (!smoke && !File.Exists(Path.Combine(root, "map.db")) && !File.Exists(Path.Combine(root, "local.key")) && File.Exists(Path.Combine(legacy, "local.key")) && File.Exists(Path.Combine(legacy, "map.db")))
        {
            try
            {
                File.Copy(Path.Combine(legacy, "local.key"), Path.Combine(root, "local.key"));
                File.Copy(Path.Combine(legacy, "map.db"), Path.Combine(root, "map.db"));
            }
            catch (IOException)
            {
                Debug.LogWarning("Eski harita kopyalanamadı");
            }
        }

        if (!smoke)
        {
            sensitivity = PlayerPrefs.GetFloat("speed", 1);
            clockRate = PlayerPrefs.GetFloat("rate", 1);
            labels = PlayerPrefs.GetInt("labels", 1) == 1;
            adaptive = PlayerPrefs.GetInt("auto", 1) == 1;
            ssr = PlayerPrefs.GetInt("ssr", 1) == 1;
            vapor = PlayerPrefs.GetFloat("fog", 1);
            density = PlayerPrefs.GetFloat("density", 1);
        }

        string saltFile = Path.Combine(root, "local.key");
        if (!File.Exists(saltFile))
            File.WriteAllText(saltFile, Guid.NewGuid().ToString());
        salt = File.ReadAllText(saltFile);
        atlas = new Atlas(Path.Combine(root, "map.db"));
        gpu = Resources.Load<ComputeShader>("Cosmos");
        Debug.Log("ORBIT ready " + gpu + " db " + atlas.ok);
        if (smoke)
        {
            atlas.Clear();
            Consume("ADV|42|-61|Test|0000180f-0000-1000-8000-00805f9b34fb|01:02|Public");
            atlas.Save();
            atlas.Dispose();
            atlas = new Atlas(Path.Combine(root, "map.db"));
            Debug.Log("Storage check " + atlas.stars.Count);
            atlas.Clear();
        }

        if ((args.Contains("-sample") || tour) && smoke)
        {
            string uuid = "0000180f-0000-1000-8000-00805f9b34fb";
            string val = "00002a19-0000-1000-8000-00805f9b34fb";
            for (int i = 0; i < 80; i++)
                Consume($"ADV|42|{-61 + (int)(6 * Mathf.Sin(i * .35f))}|ÖRNEK • Watch|{uuid}|01:02|Public");
            var sample = atlas.stars[Key("42")];
            active = sample.id;
            Consume($"VAL|42|{uuid}|{val}|52|Read");
            active = "";
            Pick(sample);
            Enter(uuid);
            Satellite(val);
            advanced = true;
        }

        explore = preview;
        if (smoke && args.Contains("-giant"))
            Landmark(1);
        if (smoke && args.Contains("-rift"))
            Landmark(2);
        var h = GetActiveWindow();
        if (h == IntPtr.Zero)
            h = FindWindow("UnityWndClass", "Bluetooth Universe V3");
        if (h == IntPtr.Zero)
            h = Proc.GetCurrentProcess().MainWindowHandle;
        Debug.Log("Unity window " + h);
        host = new Proc();
        host.StartInfo = new System.Diagnostics.ProcessStartInfo(Path.Combine(Application.dataPath, "../OrbitHost.exe"), h.ToInt64() + " " + Proc.GetCurrentProcess().Id + (preview ? " preview" : ""))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        host.OutputDataReceived += (o, e) =>
        {
            if (e.Data != null)
                inbox.Enqueue(e.Data);
        };
        host.Start();
        host.BeginOutputReadLine();
    }

    void Send(string s)
    {
        try
        {
            if (host != null && !host.HasExited)
            {
                host.StandardInput.WriteLine(s);
                host.StandardInput.Flush();
            }
        }
        catch
        {
            status = "Windows bağlantısı kesildi";
        }
    }

    string Key(string addr)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(salt + addr))).Replace("-", "").Substring(0, 20);
    }

    void Consume(string line)
    {
        string[] p = line.Split('|');
        switch (p[0])
        {
            case "KEYBUSY":
                hotBusy = true;
                break;
            case "ERROR":
                if (active == Key(p[1]))
                {
                    active = "";
                    status = "GATT • " + p[2];
                }

                break;
            case "MODE":
                Cancel();
                Debug.Log("Wallpaper mode event " + p[1]);
                explore = p[1] == "1";
                settings = false;
                paused = false;
                break;
            case "SET":
                Cancel();
                settings = true;
                scroll = Vector2.zero;
                break;
            case "QUIT":
                Application.Quit();
                break;
            case "PAUSE":
                paused = p[1] == "1";
                break;
            case "STATUS":
                status = p[1];
                break;
            case "ADV":
            {
                string id = Key(p[1]);
                if (!atlas.stars.TryGetValue(id, out var s))
                {
                    s = new Star
                    {
                        id = id,
                        seed = atlas.stars.Count
                    };
                    atlas.stars.Add(id, s);
                }

                s.address = p[1];
                s.type = p[6];
                s.last = Time.realtimeSinceStartup;
                s.seen = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
                s.Decode(AirPacket.Read(p[5], p[4], p[3]));
                s.raw = p[5];
                s.rss.Enqueue(int.Parse(p[2]));
                if (s.rss.Count > 90)
                    s.rss.Dequeue();
                s.Log("RSSI dBm", p[2]);
                if (s.raw != "")
                    s.Log("BLE HEX", s.raw);
                break;
            }

            case "SVC":
            case "VAL":
            {
                if (!atlas.stars.TryGetValue(Key(p[1]), out var s) || s.id != active)
                    return;
                s.gatt.Add(p[2]);
                s.Service(p[2]);
                if (p[0] == "VAL")
                {
                    s.data[p[2]][p[3]] = p[4] + "  " + p[5];
                    s.Log(p[3], p[4]);
                }

                break;
            }
        }
    }

    // World space uses Unity's +Z forward. CPU projection and GPU ray directions share the same lens.
    Camera lens;
    Quaternion pose;
    Vector3 pivot, aim, eye, pan;
    float yaw, pitch, orbit = 10, goal = 10, bias, clockRate = 1, sensitivity = 1;
    bool freeFlight, labels = true, adaptive = true, hotBusy, ssr = true;
    float vapor = 1, density = 1;
    int scenery;
    Vector3 giant = new Vector3(3.38f, -.26f, .65f), rift = new Vector3(-2.85f, 2.81f, .21f);
    Vector4[] kinds = new Vector4[48];
    ComputeBuffer dust;
    string pending = "";
    bool erase;
    float deadline;
    void Cancel()
    {
        pending = "";
        erase = false;
    }

    bool pairView = true;
    Quaternion flightBase = Quaternion.identity;
    void Bookmark(Vector3 where, float radius)
    {
        pairView = false;
        flightBase = Quaternion.identity;
        aim = where;
        goal = radius;
        pan = Vector3.zero;
        freeFlight = false;
        scroll = Vector2.zero;
        Cancel();
    }

    void Home()
    {
        category = "";
        Pick(null);
        yaw = pitch = 0;
        pairView = true;
    }

    void Landmark(int id)
    {
        Home();
        scenery = id;
        Bookmark(id == 1 ? giant : rift, id == 1 ? 7.4f : 2.75f);
    }

    void Galaxy(string id)
    {
        Pick(null);
        category = id;
        Bookmark(Hub(id), id == "Bilinmeyenler" ? 6.3f : 3.5f);
    }

    Vector3 Hub(string cat)
    {
        switch (cat)
        {
            case "Giyilebilir":
                return new Vector3(-5.25f, 3, 2);
            case "Kontrol":
                return new Vector3(-.44f, -3.56f, .2f);
            case "Sensör":
                return new Vector3(2.05f, 3.93f, 3.1f);
            case "Ses":
                return new Vector3(-6.64f, -3.65f, 1.5f);
            case "Telefon":
                return new Vector3(-7.75f, 1.1f, 3.5f);
            case "Bilgisayar":
                return new Vector3(6.65f, -3.2f, 1);
            case "Google servisleri":
                return new Vector3(-3.45f, -.44f, 1.25f);
            case "Üretici yayını":
                return new Vector3(-3.35f, -3.5f, .75f);
            case "Servis yayını":
                return new Vector3(-1.68f, 1.26f, 1.7f);
            default:
                return new Vector3(-6.45f, -1.35f, 1.9f);
        }
    }

    Vector3 Pos(Star s)
    {
        float a = .72f + s.seed * 2.39996f, r = (.58f + 1.84f * Mathf.Repeat(s.seed * .386f, 1)) * (s.category == "Google servisleri" ? 1 : .48f);
        return Hub(s.category) + Quaternion.Euler(-25, 0, -21) * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 7) * .125f, Mathf.Sin(a) * r);
    }

    Vector2 ToUI(Vector3 p)
    {
        Vector3 v = Quaternion.Inverse(pose) * (p - eye);
        if (v.z <= .001f)
            return new Vector2(-999, -999);
        return new Vector2(W * .5f + H * (v.x / v.z + bias), H * (.5f - v.y / v.z));
    }

    bool Hit(Vector3 center, float radius)
    {
        Vector3 ray = pose * new Vector3((Input.mousePosition.x - W * .5f) / H - bias, Input.mousePosition.y / H - .5f, 1).normalized;
        Vector3 dv = center - eye;
        float l = Vector3.Dot(dv, ray);
        return l > 0 && (dv - ray * l).sqrMagnitude < radius * radius;
    }

    bool HitRings()
    {
        Vector3 ray = pose * new Vector3((Input.mousePosition.x - W * .5f) / H - bias, Input.mousePosition.y / H - .5f, 1).normalized;
        Vector3 plane = new Vector3(-.31f, .89f, .368f).normalized;
        float dot = Vector3.Dot(plane, ray);
        if (Mathf.Abs(dot) < .0001f)
            return false;
        float z = Vector3.Dot(giant - eye, plane) / dot;
        float r = (eye + ray * z - giant).magnitude / 2.01f;
        return z > 0 && r > 1.28f && r < 2.26f;
    }

    void Body(Vector3 p, float r, float type, float seed = 0)
    {
        if (count >= bodies.Length)
            return;
        bodies[count] = new Vector4(p.x, p.y, p.z, r);
        kinds[count++] = new Vector4(type, seed, 0, 0);
    }

    void Arrange()
    {
        count = 0;
        points.Clear();
        planets.Clear();
        if (selected != null)
        {
            Vector3 center = Pos(selected);
            Body(center, .031f, selected.live ? .73f : -1);
            if (service == "")
                aim = center;
            foreach (var u in selected.data.Keys.OrderByDescending(k => k == service).ToArray())
            {
                int index = selected.data.Keys.ToList().IndexOf(u);
                float a = index * 2.39996f + .4f + clock * .08f;
                var pos = center + Quaternion.Euler(51, 0, -18) * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (.29f + .085f * (index % 5));
                if (count >= 48)
                    break;
                planets[u] = pos;
                Body(pos, .048f, 1.2f + index % 2, index + 1);
                if (service == u)
                {
                    aim = pos;
                    int j = 0;
                    foreach (var k in selected.data[u].Keys.OrderByDescending(x => x == moon))
                    {
                        j = selected.data[u].Keys.ToList().IndexOf(k);
                        float ma = j * 2.4f + clock * .24f;
                        Vector3 mp = pos + Quaternion.Euler(34, 0, 22) * new Vector3(Mathf.Cos(ma), Mathf.Sin(ma), 0) * (.092f + j * .009f);
                        if (moon == k)
                            aim = mp;
                        if (count < 48)
                        {
                            planets[k] = mp;
                            Body(mp, .012f, 2.2f, j + 8);
                        }

                        j++;
                    }
                }
            }
        }

        foreach (string cat in atlas.stars.Values.Select(x => x.category).Distinct())
            if (cat != "Google servisleri")
                Body(Hub(cat), 1.57f, 4);
        foreach (var s in atlas.stars.Values.Where(x => x != selected && (category == "" || x.category == category)).OrderByDescending(x => x.live))
        {
            if (count >= 48)
                break;
            Vector3 p = Pos(s);
            points[s] = p;
            Body(p, .031f, s.live ? Mathf.InverseLerp(-100, -35, s.rss.Last()) * .94f : -1);
        }
    }

    void KeepOutside(Vector3 center, float min)
    {
        Vector3 v = eye - center;
        if (v.sqrMagnitude < min * min)
            eye = center + (v.sqrMagnitude > .0001f ? v.normalized : Vector3.back) * min;
    }

    bool Eclipsed()
    {
        Vector3 path = rift - eye;
        float distance = path.magnitude;
        float front = Vector3.Dot(giant - eye, path.normalized);
        return front > 0 && front < distance && (giant - eye - path.normalized * front).sqrMagnitude < 2.01f * 2.01f;
    }

    Quaternion Duo(float around, float tilt)
    {
        var axis = (giant - rift).normalized;
        return Quaternion.AngleAxis(around, axis) * Quaternion.AngleAxis(Mathf.Clamp(tilt, -19, 19), Vector3.Cross(Vector3.forward, axis).normalized);
    }

    float FitDistance() => Mathf.Max(10.8f, 6f * H / Mathf.Max(200, W - 444) * 2);
    void TestDuo()
    {
        int total = 0, fail = 0;
        for (int a = 0; a < 360; a += 5)
            for (int b = -19; b <= 19; b += 19)
            {
                var rot = Quaternion.Inverse(Duo(a, b));
                var mid = (giant + rift) * .5f;
                Vector3 g = rot * (giant - mid) + Vector3.forward * FitDistance(), u = rot * (rift - mid) + Vector3.forward * FitDistance();
                if (Vector3.Angle(g, u) * Mathf.Deg2Rad <= Mathf.Asin(2.01f / g.magnitude) + Mathf.Asin(.41f / u.magnitude) || Mathf.Abs(u.y / u.z) > .44f || Mathf.Abs(u.x / u.z) > (W - 450) * .5f / H)
                    fail++;
                total++;
            }

        Debug.Log("Duo sweep " + total + " failures " + fail);
    }

    void Pilot(float dt)
    {
        if (Time.realtimeSinceStartup > deadline)
            Cancel();
        if (explore && !settings && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.T)))
            Home();
        if (explore && !settings && Input.GetKeyDown(KeyCode.B))
            Landmark(2);
        if (explore && !settings && Input.mousePosition.x < W - 402)
        {
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.8f * sensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.8f * sensitivity, -87f, 87f);
            }

            if (pairView)
                pitch = Mathf.Clamp(pitch, -19, 19);
            var turn = pairView ? Duo(yaw, pitch) : flightBase * Quaternion.Euler(pitch, yaw, 0);
            Vector3 travel = new Vector3((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0), (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            if (Input.GetKeyDown(KeyCode.F) || (!freeFlight && travel.sqrMagnitude > 0))
            {
                if (freeFlight)
                {
                    if (scenery == 0 && category == "" && selected == null)
                        Home();
                    else
                    {
                        Bookmark(aim, goal);
                        yaw = pitch = 0;
                    }
                }
                else
                {
                    freeFlight = true;
                    pan = eye;
                    pairView = false;
                    flightBase = pose;
                    yaw = pitch = 0;
                }
            }

            float wheel = Input.mouseScrollDelta.y;
            if (freeFlight)
            {
                pan += turn * (travel.normalized * dt * (Input.GetKey(KeyCode.LeftShift) ? 2.8f : .6f) * Mathf.Clamp(orbit, .08f, 15) + Vector3.forward * wheel * orbit * .085f);
            }
            else
            {
                float min = pairView ? FitDistance() : scenery == 1 ? 2.16f : scenery == 2 ? 1.15f : moon != "" ? .016f : service != "" ? .056f : selected != null ? .052f : .09f;
                goal = Mathf.Clamp(goal * Mathf.Pow(.81f, wheel), min, 55);
            }

            if (!pairView && Input.GetMouseButton(2))
                pan -= turn * new Vector3(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"), 0) * (.024f * orbit);
        }

        float k = 1 - Mathf.Exp(-dt * 6.6f);
        if (pairView)
        {
            aim = (giant + rift) * .5f;
            goal = Mathf.Max(goal, FitDistance());
        }

        var rotation = explore ? (pairView ? Duo(yaw, pitch) : flightBase * Quaternion.Euler(pitch, yaw, 0)) : Quaternion.Euler(3 * Mathf.Sin(clock * .05f), 6 * Mathf.Sin(clock * .038f), 0);
        pose = Quaternion.Slerp(pose, rotation, k);
        bias = Mathf.Lerp(bias, explore ? -198f / H : 0, k);
        orbit = Mathf.Lerp(orbit, explore ? goal : 10, k);
        pivot = Vector3.Lerp(pivot, explore ? aim + (freeFlight ? Vector3.zero : pan) : Vector3.zero, k);
        eye = explore && freeFlight ? pan : pivot - pose * Vector3.forward * orbit;
        // Keep the observer above the cloud layer and outside the capture radius.
        KeepOutside(giant, 2.09f);
        KeepOutside(rift, .89f);
        if (explore && freeFlight)
            pan = eye;
        lens.transform.SetPositionAndRotation(eye, pose);
    }

    void Resize()
    {
        int w = Mathf.CeilToInt(W * scale / 8) * 8, h = Mathf.CeilToInt(H * scale / 8) * 8;
        if (screen && screen.width == w && screen.height == h)
            return;
        RenderTexture RT()
        {
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf)
            {
                enableRandomWrite = true
            };
            rt.Create();
            return rt;
        }

        if (screen)
        {
            screen.Release();
            scene.Release();
            Destroy(screen);
            Destroy(scene);
        }

        screen = RT();
        scene = RT();
        dust?.Release();
        dust = new ComputeBuffer(w * h, 4);
    }

    void Draw()
    {
        Resize();
        int w = screen.width, h = screen.height;
        gpu.SetVector("umbra", rift);
        gpu.SetVector("aurelia", giant);
        gpu.SetFloat("vapor", vapor);
        gpu.SetInt("ssr", ssr ? 1 : 0);
        gpu.SetInts("res", w, h);
        gpu.SetFloat("t", clock);
        gpu.SetVector("eye", lens.transform.position);
        gpu.SetVector("rightV", lens.transform.right);
        gpu.SetVector("upV", lens.transform.up);
        gpu.SetVector("forwardV", lens.transform.forward);
        gpu.SetFloat("bias", bias);
        gpu.SetVectorArray("kinds", kinds);
        for (int pass = 0; pass < 3; pass++)
            gpu.SetBuffer(pass, "dust", dust);
        gpu.SetFloat("quality", scale);
        gpu.SetInt("count", count);
        gpu.SetVectorArray("bodies", bodies);
        gpu.SetTexture(0, "frame", scene);
        gpu.Dispatch(0, w / 8, h / 8, 1);
        gpu.SetTexture(2, "source", scene);
        if (density > .001f)
            gpu.Dispatch(2, Mathf.Max(1, (int)(1200 * density * scale)), 1, 1);
        gpu.SetTexture(1, "source", scene);
        gpu.SetTexture(1, "frame", screen);
        gpu.Dispatch(1, w / 8, h / 8, 1);
    }

    int gui;
    bool grabbed, desk, tour;
    int checkStep;
    int phase;
    float startTime;
    void Update()
    {
        for (int i = 0; i < 300 && inbox.TryDequeue(out var line); i++)
            Consume(line);
        var now = Time.realtimeSinceStartup;
        if (now > nextSave)
        {
            atlas.Save();
            nextSave = now + 20;
        }

        Application.targetFrameRate = paused ? 3 : explore ? 60 : 30;
        if (desk)
        {
            float elapsed = now - startTime;
            if (phase == 0 && elapsed > 4)
            {
                Debug.Log($"Desk {W}x{H} GUI {gui} FPS {1 / avg} paused {paused} state {explore}");
                ScreenCapture.CaptureScreenshot(Path.Combine(root, "wall.png"));
                phase++;
            }

            if (phase == 1 && elapsed > 5)
            {
                Send("OPEN");
                phase++;
            }

            if (phase == 2 && elapsed > 7)
            {
                Debug.Log($"Open {W}x{H} GUI {gui} FPS {1 / avg} state {explore}");
                var detected = atlas.stars.Values.FirstOrDefault(v => v.payloads.Count > 0);
                if (detected != null)
                {
                    Pick(detected);
                    Enter(detected.payloads.Keys.First());
                    advanced = true;
                }
                else if (atlas.stars.Count > 0)
                    Pick(atlas.stars.Values.First());
                phase++;
            }

            if (phase == 3 && elapsed > 9)
            {
                Debug.Log("At service " + service + " FPS " + (1 / avg) + " scale " + scale);
                ScreenCapture.CaptureScreenshot(Path.Combine(root, "detail.png"));
                phase++;
            }

            if (phase == 4 && elapsed > 10)
            {
                Home();
                Send("ESC");
                phase++;
            }

            if (elapsed > 12)
            {
                Debug.Log($"Restored {explore} {status}");
                Application.Quit();
            }
        }

        if (tour)
        {
            float elapsed = now - startTime;
            if (checkStep == 0)
            {
                TestDuo();
                Home();
                checkStep++;
            }

            if (checkStep == 1 && elapsed > 2)
            {
                Capture("atlas");
                checkStep++;
            }

            if (checkStep == 2 && elapsed > 2.6f)
            {
                Landmark(1);
                pitch = -17;
                yaw = -33;
                checkStep++;
            }

            if (checkStep == 3 && elapsed > 4.7f)
            {
                Capture("giant");
                checkStep++;
            }

            if (checkStep == 4 && elapsed > 5.3f)
            {
                Landmark(2);
                checkStep++;
            }

            if (checkStep == 5 && elapsed > 7.6f)
            {
                Capture("rift");
                checkStep++;
            }

            if (checkStep == 6 && elapsed > 8.2f)
            {
                Landmark(1);
                var rot = Quaternion.LookRotation(rift - giant).eulerAngles;
                pitch = rot.x;
                yaw = rot.y;
                checkStep++;
            }

            if (checkStep == 7 && elapsed > 10.4f)
            {
                Debug.Log("Occluded: " + Eclipsed());
                Capture("eclipse");
                checkStep++;
            }

            if (checkStep == 8 && elapsed > 11)
            {
                Landmark(2);
                var rot = Quaternion.LookRotation(giant - rift).eulerAngles;
                pitch = rot.x;
                yaw = rot.y;
                checkStep++;
            }

            if (checkStep == 9 && elapsed > 13.5f)
            {
                Debug.Log("Foreground: " + !Eclipsed());
                Capture("foreground");
                checkStep++;
            }

            if (checkStep == 10 && elapsed > 14)
            {
                Landmark(2);
                checkStep++;
            }

            if (checkStep == 11 && elapsed > 16)
            {
                Debug.Log("Return: " + !Eclipsed());
                Capture("return");
                checkStep++;
            }

            if (checkStep == 12 && elapsed > 16.4f)
            {
                Home();
                yaw = 125;
                pitch = 17;
                checkStep++;
            }

            if (checkStep == 13 && elapsed > 18.3f)
            {
                Capture("pair");
                checkStep++;
            }

            if (elapsed > 19.3f)
                Application.Quit();
        }

        if (paused)
            return;
        float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
        clock += dt * clockRate;
        avg = Mathf.Lerp(avg, dt, .06f);
        if (now > nextAdjust)
        {
            float budget = 1f / Application.targetFrameRate;
            scale = !adaptive ? 1 : Mathf.Clamp(scale + (avg > budget * 1.2f ? -.075f : avg < budget * 1.06f ? .035f : 0), .5f, 1);
            nextAdjust = now + 2;
        }

        if (explore)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cancel();
                if (preview)
                    Application.Quit();
                else
                    Send("ESC");
            }
        }

        Arrange();
        Pilot(dt);
        Draw();
        if (!tour && !desk && smoke && Time.realtimeSinceStartup - startTime > 3 && !grabbed)
        {
            grabbed = true;
            Debug.Log("Smoke broadcasts " + atlas.stars.Count + " " + status + " / " + string.Join(",", atlas.stars.Values.GroupBy(v => v.category).Select(g => g.Key + "=" + g.Count())) + " / services " + atlas.stars.Values.Sum(v => v.data.Count) + " FPS " + 1 / avg);
            Debug.Log("res " + W + " " + H + " gui " + gui + " " + screen.IsCreated());
            RenderTexture.active = screen;
            Texture2D snap = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false, true);
            snap.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
            snap.Apply();
            File.WriteAllBytes(Path.Combine(root, "render.png"), snap.EncodeToPNG());
            RenderTexture.active = null;
            ScreenCapture.CaptureScreenshot(Path.Combine(root, "preview.png"));
        }

        if (!tour && !desk && smoke && Time.realtimeSinceStartup - startTime > 5)
            Application.Quit();
    }

    void Capture(string file)
    {
        Debug.Log(file + " FPS " + (1 / avg) + " scale " + scale + " camera " + eye + " zoom " + orbit);
        ScreenCapture.CaptureScreenshot(Path.Combine(root, file + ".png"));
    }

    void OnApplicationQuit()
    {
        dust?.Release();
        Send("EXIT");
        atlas?.Dispose();
    }
}
