using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;
using System.Drawing;
using System.Text;

class Host : Form
{
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr w, int i, uint m, uint k);
    [DllImport("user32.dll")]
    static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")]
    static extern IntPtr FindWindowEx(IntPtr w, IntPtr p, string c, string t);
    delegate bool Callback(IntPtr w, IntPtr x);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Callback cb, IntPtr p);
    [DllImport("user32.dll")]
    static extern IntPtr SendMessageTimeout(IntPtr w, int m, IntPtr a, IntPtr b, int f, int t, out IntPtr r);
    [DllImport("user32.dll")]
    static extern IntPtr SetParent(IntPtr w, IntPtr parent);
    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr w);
    [DllImport("user32.dll")]
    static extern int GetClassName(IntPtr w, StringBuilder sb, int count);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr w);
    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr w, int i, int v);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr w, IntPtr z, int x, int y, int width, int height, int flags);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr w, out RECT r);
    [DllImport("user32.dll")]
    static extern bool ScreenToClient(IntPtr w, ref Point p);
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    struct RECT
    {
        public int l, t, r, b;
    }

    IntPtr win, worker;
    bool explore, paused, preview;
    NotifyIcon tray;
    Timer timer = new Timer();
    BluetoothLEAdvertisementWatcher watch = new BluetoothLEAdvertisementWatcher();
    static void Say(params object[] s)
    {
        Console.WriteLine(string.Join("|", s));
    }

    static string Hex(IBuffer b)
    {
        if (b == null)
            return "";
        byte[] data = new byte[b.Length];
        using (var r = DataReader.FromBuffer(b))
            r.ReadBytes(data);
        return BitConverter.ToString(data).Replace("-", "");
    }

    static string Clean(string s)
    {
        return new string (s.Where(c => !char.IsControl(c) && c != '|' && c != '<' && c != '>').Take(40).ToArray());
    }

    void Scan()
    {
        watch.ScanningMode = BluetoothLEScanningMode.Passive;
        watch.Received += (w, e) =>
        {
            try
            {
                var a = e.Advertisement;
                Say("ADV", e.BluetoothAddress, e.RawSignalStrengthInDBm, Clean(a.LocalName), string.Join(",", a.ServiceUuids), string.Join(" ", a.DataSections.Select(d => d.DataType.ToString("X2") + ":" + Hex(d.Data))), e.BluetoothAddressType);
            }
            catch
            {
            }
        };
        watch.Stopped += (w, e) => Say("STATUS", "BLE • " + e.Error);
        Restart();
    }

    void Restart()
    {
        try
        {
            watch.Start();
            Say("STATUS", "BLE • Pasif tarama");
        }
        catch
        {
            Say("STATUS", "Bluetooth kullanılamıyor");
        }
    }

    BluetoothLEDevice dev;
    List<GattDeviceService> services = new List<GattDeviceService>();
    int generation;
    void CloseDevice()
    {
        generation++;
        foreach (var s in services)
        {
            try
            {
                s.Dispose();
            }
            catch
            {
            }
        }

        services.Clear();
        if (dev != null)
        {
            try
            {
                dev.Dispose();
            }
            catch
            {
            }
        }

        dev = null;
    }

    async void Read(string[] cmd)
    {
        CloseDevice();
        int id = generation;
        try
        {
            Say("STATUS", "GATT • Bağlanıyor");
            var d = await BluetoothLEDevice.FromBluetoothAddressAsync(ulong.Parse(cmd[1]), (BluetoothAddressType)Enum.Parse(typeof(BluetoothAddressType), cmd[2]));
            if (id != generation)
            {
                if (d != null)
                    d.Dispose();
                return;
            }

            dev = d;
            if (dev == null)
                throw new Exception("Cihaz erişilemiyor");
            var result = await dev.GetGattServicesAsync(BluetoothCacheMode.Uncached);
            if (id != generation)
                return;
            if (result.Status != GattCommunicationStatus.Success)
                throw new Exception(result.Status.ToString());
            services.AddRange(result.Services);
            foreach (var s in result.Services)
            {
                if (id != generation)
                    return;
                Say("SVC", cmd[1], s.Uuid);
                var chars = await s.GetCharacteristicsAsync();
                if (id != generation)
                    return;
                foreach (var ch in chars.Characteristics)
                {
                    var key = ch.Uuid.ToString();
                    Say("VAL", cmd[1], s.Uuid, key, "", ch.CharacteristicProperties);
                    try
                    {
                        if (ch.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read))
                        {
                            var v = await ch.ReadValueAsync(BluetoothCacheMode.Uncached);
                            if (id != generation)
                                return;
                            Say("VAL", cmd[1], s.Uuid, key, v.Status == GattCommunicationStatus.Success ? Hex(v.Value) : v.Status.ToString(), ch.CharacteristicProperties);
                        }

                        if (ch.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify))
                        {
                            var service = s.Uuid;
                            ch.ValueChanged += (o, e) =>
                            {
                                if (id == generation)
                                    Say("VAL", cmd[1], service, key, Hex(e.CharacteristicValue), "Notify");
                            };
                            await ch.WriteClientCharacteristicConfigurationDescriptorAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify);
                            if (id != generation)
                                return;
                        }
                    }
                    catch
                    {
                        if (id != generation)
                            return;
                    }
                }
            }

            Say("STATUS", "GATT • " + services.Count + " servis");
        }
        catch (Exception e)
        {
            if (id == generation)
            {
                CloseDevice();
                Say("ERROR", cmd[1], Clean(e.Message));
            }
        }
    }

    IntPtr Desktop()
    {
        var p = FindWindow("Progman", null);
        IntPtr r, found = IntPtr.Zero;
        SendMessageTimeout(p, 0x52c, IntPtr.Zero, IntPtr.Zero, 2, 1200, out r);
        EnumWindows((w, x) =>
        {
            if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                found = FindWindowEx(IntPtr.Zero, w, "WorkerW", null);
            return found == IntPtr.Zero;
        }, IntPtr.Zero);
        return found;
    }

    void Mode(bool on)
    {
        if (preview)
            return;
        if (!on && !IsWindow(worker))
            worker = Desktop();
        if (!on && worker == IntPtr.Zero)
        {
            Say("STATUS", "Masaüstü bulunamadı");
            on = true;
        }

        var b = Screen.PrimaryScreen.Bounds;
        var pt = b.Location;
        if (on)
        {
            SetParent(win, IntPtr.Zero);
            SetWindowLong(win, -16, unchecked((int)0x90000000));
        }
        else
        {
            SetWindowLong(win, -16, 0x50000000);
            SetParent(win, worker);
            ScreenToClient(worker, ref pt);
            if (GetParent(win) != worker)
            {
                Mode(true);
                return;
            }
        }

        SetWindowPos(win, IntPtr.Zero, pt.X, pt.Y, b.Width, b.Height, 0x60 | (on ? 0 : 16));
        if (on)
            SetForegroundWindow(win);
        explore = on;
        Say("MODE", on ? 1 : 0);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)
            Mode(!explore);
        base.WndProc(ref m);
    }

    void Stop()
    {
        timer.Stop();
        if (tray != null)
            tray.Dispose();
        CloseDevice();
        watch.Stop();
        Application.ExitThread();
    }

    void Run(string[] args)
    {
        if (args.Length < 2 || Console.IsInputRedirected == false)
            return;
        uint pid = uint.Parse(args[1]);
        uint owner;
        win = new IntPtr(long.Parse(args[0]));
        preview = args.Length > 2;
        GetWindowThreadProcessId(win, out owner);
        if (owner != pid || win == IntPtr.Zero)
        {
            win = IntPtr.Zero;
            EnumWindows((w, x) =>
            {
                uint v;
                GetWindowThreadProcessId(w, out v);
                var sb = new StringBuilder(128);
                GetClassName(w, sb, 128);
                if (v == pid && sb.ToString() == "UnityWndClass")
                {
                    win = w;
                    return false;
                }

                return true;
            }, IntPtr.Zero);
        }

        if (win == IntPtr.Zero)
            return;
        var h = Handle;
        if (!preview)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Keşif / Masaüstü", null, (o, e) => Mode(!explore));
            menu.Items.Add("Ayarlar", null, (o, e) =>
            {
                Mode(true);
                Say("SET");
            });
            menu.Items.Add("Çıkış", null, (o, e) => Say("QUIT"));
            tray = new NotifyIcon
            {
                Icon = SystemIcons.Information,
                Text = "Bluetooth Universe V3",
                Visible = true,
                ContextMenuStrip = menu
            };
            tray.DoubleClick += (o, e) => Mode(!explore);
            Mode(false);
            if (!RegisterHotKey(h, 1, 0x4002, 32))
                Say("KEYBUSY");
        }

        Scan();
        timer.Interval = 1000;
        timer.Tick += (o, e) =>
        {
            uint own;
            GetWindowThreadProcessId(win, out own);
            if (!IsWindow(win) || own != pid)
            {
                Stop();
                return;
            }

            if (!preview && !explore)
            {
                if (!IsWindow(worker) || GetParent(win) != worker)
                    Mode(false);
                var fg = GetForegroundWindow();
                RECT rect;
                var b = Screen.PrimaryScreen.Bounds;
                bool pause = fg != win && fg != worker && fg != FindWindow("Progman", null) && FindWindowEx(fg, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero && GetWindowRect(fg, out rect) && rect.l <= 0 && rect.t <= 0 && rect.r >= b.Width && rect.b >= b.Height;
                if (pause != paused)
                {
                    paused = pause;
                    Say("PAUSE", pause ? 1 : 0);
                }
            }
            else if (paused)
            {
                paused = false;
                Say("PAUSE", 0);
            }

            if (watch.Status == BluetoothLEAdvertisementWatcherStatus.Aborted || watch.Status == BluetoothLEAdvertisementWatcherStatus.Stopped)
                Restart();
        };
        timer.Start();
        Task.Run(() =>
        {
            try
            {
                for (;;)
                {
                    var line = Console.ReadLine();
                    if (line == null)
                        break;
                    var c = line.Split('|');
                    BeginInvoke((Action)(() =>
                    {
                        switch (c[0])
                        {
                            case "READ":
                                Read(c);
                                break;
                            case "CLOSE":
                                CloseDevice();
                                break;
                            case "OPEN":
                                Mode(true);
                                break;
                            case "ESC":
                                Mode(false);
                                break;
                            case "EXIT":
                                Stop();
                                break;
                        }
                    }));
                }
            }
            catch
            {
            }

            try
            {
                BeginInvoke((Action)Stop);
            }
            catch
            {
            }
        });
        Application.Run();
    }

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        new Host().Run(args);
    }
}
