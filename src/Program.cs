// Speaker Mute: sets the audio outputs you choose to 0 when you join the network you choose.
// Builds with the C# 5 compiler that ships with Windows (see build.ps1).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Speaker Mute")]
[assembly: AssemblyProduct("Speaker Mute")]
[assembly: AssemblyDescription("Turns your speakers to 0 when you join a network you choose.")]
[assembly: AssemblyCompany("katsos")]
[assembly: AssemblyCopyright("Copyright (c) 2026 katsos. MIT License.")]

static class Program
{
    internal const string TaskName = "Speaker Mute";
    internal static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
    internal static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpeakerMute", "config.txt");
    internal static readonly string InstallDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "SpeakerMute");
    internal static readonly string InstalledExe = Path.Combine(InstallDir, "SpeakerMute.exe");
    internal static readonly string ShortcutPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Speaker Mute.lnk");

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--run") { RunOnce(); return; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // --screenshots <dir>: renders the window with made-up data for the README, then exits.
        string shotDir = args.Length > 1 && args[0] == "--screenshots" ? args[1] : null;
        Application.Run(new SettingsForm(shotDir));
    }

    // Background mode, started by the scheduled task. Does nothing off the chosen network.
    static void RunOnce()
    {
        Config cfg = Config.Load();
        if (cfg.Network.Length > 0 && Networks.Connected().Contains(cfg.Network, StringComparer.OrdinalIgnoreCase))
            AudioOutputs.Zero(cfg.Devices);
    }

    // Copies the exe to a stable place (people run it from Downloads) and adds a Start Menu entry.
    internal static void Install()
    {
        if (!string.Equals(Path.GetFullPath(Application.ExecutablePath), InstalledExe, StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(InstallDir);
            File.Copy(Application.ExecutablePath, InstalledExe, true);
        }
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link = shell.CreateShortcut(ShortcutPath);
        link.TargetPath = InstalledExe;
        link.WorkingDirectory = InstallDir;
        link.Description = "Choose which speakers to turn to 0 on which network";
        link.Save();
    }
}

class Config
{
    public string Network = "";
    public List<string> Devices = new List<string>();

    // config.txt: first line is the network, every other line is an output name.
    public static Config Load()
    {
        var c = new Config();
        if (!File.Exists(Program.ConfigPath)) return c;
        string[] lines = File.ReadAllLines(Program.ConfigPath, Encoding.UTF8);
        if (lines.Length > 0) c.Network = lines[0].Trim();
        c.Devices = lines.Skip(1).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        return c;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Program.ConfigPath));
        File.WriteAllLines(Program.ConfigPath, new[] { Network }.Concat(Devices), new UTF8Encoding(false));
    }
}

static class Networks
{
    // Windows Network List Manager: the same names Windows shows in Settings > Network.
    static List<string> Get(int which)
    {
        var names = new List<string>();
        try
        {
            dynamic nlm = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
            foreach (dynamic n in nlm.GetNetworks(which)) names.Add((string)n.GetName());
        }
        catch (COMException) { }
        return names.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToList();
    }

    public static List<string> Connected() { return Get(1); }
    public static List<string> Known() { return Get(3); }
}

static class AutoRun
{
    public static bool IsOn()
    {
        string output;
        return Schtasks("/Query /TN \"" + Program.TaskName + "\"", out output) == 0;
    }

    // Runs "<exe> --run" when any network connects, at log on, and at unlock.
    public static void Enable(string exe)
    {
        string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        string query = SecurityElement.Escape(
            "<QueryList><Query Id=\"0\" Path=\"Microsoft-Windows-NetworkProfile/Operational\">" +
            "<Select Path=\"Microsoft-Windows-NetworkProfile/Operational\">*[System[EventID=10000]]</Select></Query></QueryList>");
        string xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\n" +
            "<RegistrationInfo><Description>Speaker Mute: sets chosen speakers to 0 on a chosen network.</Description></RegistrationInfo>\n" +
            "<Triggers>\n" +
            "<EventTrigger><Enabled>true</Enabled><Delay>PT5S</Delay><Subscription>" + query + "</Subscription></EventTrigger>\n" +
            "<LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId></LogonTrigger>\n" +
            "<SessionStateChangeTrigger><Enabled>true</Enabled><StateChange>SessionUnlock</StateChange><UserId>" + user + "</UserId></SessionStateChangeTrigger>\n" +
            "</Triggers>\n" +
            "<Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>\n" +
            "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
            "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT1M</ExecutionTimeLimit><Enabled>true</Enabled></Settings>\n" +
            "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--run</Arguments></Exec></Actions>\n" +
            "</Task>";
        string file = Path.Combine(Path.GetTempPath(), "SpeakerMute-task.xml");
        File.WriteAllText(file, xml, Encoding.Unicode);
        try
        {
            string output;
            if (Schtasks("/Create /TN \"" + Program.TaskName + "\" /XML \"" + file + "\" /F", out output) != 0)
                throw new InvalidOperationException(output.Trim());
        }
        finally { File.Delete(file); }
    }

    public static void Disable()
    {
        string output;
        if (IsOn() && Schtasks("/Delete /TN \"" + Program.TaskName + "\" /F", out output) != 0)
            throw new InvalidOperationException(output.Trim());
    }

    static int Schtasks(string args, out string output)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (Process p = Process.Start(psi))
        {
            output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit();
            return p.ExitCode;
        }
    }
}

// ---------- Windows Core Audio ----------
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume { int f(); int g(); int h(); int i(); int SetMasterVolumeLevelScalar(float level, Guid ctx); }
[StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid fmtid; public int pid; }
[StructLayout(LayoutKind.Sequential)] struct PropVar { public short vt; short a, b, c; public IntPtr p; IntPtr pad; }
[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore { int f(); int g(); int GetValue(ref PropKey key, out PropVar v); }
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    int OpenPropertyStore(int access, out IPropertyStore store);
}
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection { int GetCount(out int n); int Item(int i, out IMMDevice dev); }
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator { int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection c); }
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

static class AudioOutputs
{
    static IEnumerable<KeyValuePair<string, IMMDevice>> All()
    {
        IMMDeviceCollection c;
        // Outputs that are active (1) or unplugged (8): built-in speakers sharing a jack
        // with headphones show as unplugged while the headphones are in.
        ((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(0, 9, out c);
        int n;
        c.GetCount(out n);
        var friendlyName = new PropKey { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
        for (int i = 0; i < n; i++)
        {
            IMMDevice d;
            c.Item(i, out d);
            IPropertyStore s;
            d.OpenPropertyStore(0, out s);
            PropVar v;
            s.GetValue(ref friendlyName, out v);
            string name = Marshal.PtrToStringUni(v.p);
            if (!string.IsNullOrEmpty(name)) yield return new KeyValuePair<string, IMMDevice>(name, d);
        }
    }

    public static List<string> Names()
    {
        return All().Select(o => o.Key).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
    }

    public static List<string> Zero(IEnumerable<string> names)
    {
        var want = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        var done = new List<string>();
        foreach (var o in All())
        {
            if (!want.Contains(o.Key)) continue;
            Guid iid = typeof(IAudioEndpointVolume).GUID;
            object vol;
            o.Value.Activate(ref iid, 23, IntPtr.Zero, out vol);
            ((IAudioEndpointVolume)vol).SetMasterVolumeLevelScalar(0f, Guid.Empty);
            done.Add(o.Key);
        }
        return done;
    }
}

// ---------- Settings window ----------
class SettingsForm : Form
{
    readonly ComboBox network = new ComboBox { Width = 340, DropDownStyle = ComboBoxStyle.DropDown, AccessibleName = "Network" };
    readonly CheckedListBox outputs = new CheckedListBox { Width = 340, Height = 120, CheckOnClick = true, AccessibleName = "Outputs to set to 0" };
    readonly CheckBox auto = new CheckBox { Text = "&Run automatically (connect, log on, unlock)", AutoSize = true, Margin = new Padding(0, 8, 0, 8) };
    readonly Button save = new Button { Text = "&Save", AutoSize = true };
    readonly Button now = new Button { Text = "Set to 0 &now", AutoSize = true };
    readonly bool demo;

    public SettingsForm(string shotDir)
    {
        demo = shotDir != null;
        Text = "Speaker Mute " + Program.Version;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(12);

        var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        Controls.Add(flow);

        Config cfg = Config.Load();
        List<string> connected = Networks.Connected();
        List<string> known = Networks.Known();
        List<string> devices = AudioOutputs.Names();
        bool autoOn = AutoRun.IsOn();
        if (demo)
        {
            connected = new List<string> { "Office Wi-Fi" };
            known = new List<string> { "Café Guest", "Home", "Office Wi-Fi" };
            devices = new List<string> { "Display Audio (HDMI)", "Headphones (Bluetooth)", "Headphones (Built-in Audio)", "Speakers (Built-in Audio)" };
            cfg = new Config { Network = "Office Wi-Fi", Devices = new List<string> { "Speakers (Built-in Audio)" } };
            autoOn = true;
        }

        flow.Controls.Add(Label("&Network that means \"I'm at this place\":"));
        foreach (string n in known.Union(connected).Union(new[] { cfg.Network }).Where(n => n.Length > 0).OrderBy(n => n)) network.Items.Add(n);
        string startNetwork = cfg.Network.Length > 0 ? cfg.Network : connected.FirstOrDefault() ?? "";
        flow.Controls.Add(network);
        Label connectedLabel = Label("Connected now: " + (connected.Count > 0 ? string.Join(", ", connected) : "nothing"));
        connectedLabel.ForeColor = SystemColors.GrayText;
        connectedLabel.Margin = new Padding(0, 2, 0, 0);
        flow.Controls.Add(connectedLabel);

        flow.Controls.Add(Label("&Outputs to set to 0 there:"));
        foreach (string d in devices) outputs.Items.Add(d);
        flow.Controls.Add(outputs);
        List<string> chosen = cfg.Devices;
        Load += delegate
        {
            network.Text = startNetwork;
            for (int i = 0; i < outputs.Items.Count; i++)
                outputs.SetItemChecked(i, chosen.Contains((string)outputs.Items[i], StringComparer.OrdinalIgnoreCase));
        };

        auto.Checked = autoOn;
        flow.Controls.Add(auto);

        var buttons = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
        buttons.Controls.Add(save);
        buttons.Controls.Add(now);
        flow.Controls.Add(buttons);
        AcceptButton = save;

        save.Click += delegate { Save(); };
        now.Click += delegate
        {
            List<string> done = demo ? Checked() : AudioOutputs.Zero(Checked());
            MessageBox.Show(this, done.Count > 0 ? "Set to 0:\n" + string.Join("\n", done) : "Nothing checked.", "Speaker Mute");
        };

        if (demo) TakeScreenshots(shotDir);
    }

    static Label Label(string text) { return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 8, 0, 2) }; }

    List<string> Checked() { return outputs.CheckedItems.Cast<string>().ToList(); }

    void Save()
    {
        if (auto.Checked && (network.Text.Trim().Length == 0 || Checked().Count == 0))
        {
            MessageBox.Show(this, "Pick a network and at least one output first.", "Speaker Mute", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            new Config { Network = network.Text.Trim(), Devices = Checked() }.Save();
            Program.Install();
            if (auto.Checked) AutoRun.Enable(Program.InstalledExe); else AutoRun.Disable();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Couldn't save: " + ex.Message, "Speaker Mute", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---- README screenshots (made-up data only) ----
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);

    void SaveWindowImage(string path)
    {
        RECT r;
        DwmGetWindowAttribute(Handle, 9 /* extended frame bounds */, out r, Marshal.SizeOf(typeof(RECT)));
        using (var bmp = new Bitmap(r.R - r.L, r.B - r.T))
        {
            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.L, r.T, 0, 0, bmp.Size);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    void TakeScreenshots(string dir)
    {
        TopMost = true;
        int step = 0;
        var timer = new Timer { Interval = 900 };
        timer.Tick += delegate
        {
            if (step == 0) { step = 1; outputs.ClearSelected(); ActiveControl = save; SaveWindowImage(Path.Combine(dir, "settings.png")); BeginInvoke(new Action(now.PerformClick)); }
            else if (step == 1) { step = 2; SaveWindowImage(Path.Combine(dir, "set-to-zero.png")); SendKeys.Send("{ENTER}"); }
            else { timer.Stop(); Close(); }
        };
        Shown += delegate { timer.Start(); };
    }
}
