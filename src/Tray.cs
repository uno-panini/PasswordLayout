using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Раскладка паролей")]
[assembly: AssemblyProduct("PasswordLayout")]
[assembly: AssemblyDescription("Английская раскладка при вводе паролей")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: ComVisible(false)]

namespace PasswordLayout
{
    internal static class Startup
    {
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string KeyName = "PasswordLayout";
        private static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }
        public static bool Enabled
        {
            get
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Run))
                    return key != null && String.Equals(key.GetValue(KeyName) as string, Command,
                        StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void Set(bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Run))
            {
                string path = key.GetValue(KeyName) as string;
                if (path != null && !String.Equals(path, Command, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("В автозагрузке уже есть другая программа с таким именем.");
                if (enabled) key.SetValue(KeyName, Command, RegistryValueKind.String);
                else key.DeleteValue(KeyName, false);
            }
        }
    }

    internal sealed class Tray : ApplicationContext
    {
        private const string Name = "Раскладка паролей";
        private const string Single = @"Local\PasswordLayout.1.1b0ba3f2-4c79-42f3-a351-cdb93188732c";
        private const string StopName = Single + ".Exit";
        private delegate void WinEventProc(IntPtr hook, uint type, IntPtr hwnd,
            int objectId, int childId, uint threadId, uint time);
        [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(
            uint first, uint last, IntPtr dll, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr mode);

        private readonly Switcher switcher;
        private readonly NotifyIcon tray;
        private readonly ContextMenu menu;
        private readonly Icon normal = MakeIcon(false), paused = MakeIcon(true);
        private readonly WinEventProc onFocus;
        private readonly IntPtr foreground, focus;
        private readonly EventWaitHandle exit = new EventWaitHandle(false, EventResetMode.AutoReset, StopName);
        private readonly RegisteredWaitHandle exitWait;

        private Tray()
        {
            var pause = new MenuItem("Приостановить");
            var startup = new MenuItem("Запускать при входе в Windows");
            var quit = new MenuItem("Выйти", delegate { ExitThread(); });
            menu = new ContextMenu(new[] { pause, startup, new MenuItem("-"), quit });
            tray = new NotifyIcon { Text = Name + " · EN", Icon = normal, ContextMenu = menu };
            switcher = new Switcher();
            pause.Click += delegate
            {
                switcher.Paused = !switcher.Paused;
                pause.Text = switcher.Paused ? "Возобновить" : "Приостановить";
                tray.Text = switcher.Paused ? Name + " · Приостановлено" : Name + " · EN";
                tray.Icon = switcher.Paused ? paused : normal;
            };
            tray.DoubleClick += delegate { pause.PerformClick(); };
            menu.Popup += delegate { startup.Checked = Startup.Enabled; };
            startup.Click += delegate
            {
                try { Startup.Set(!Startup.Enabled); }
                catch (Exception e) { MessageBox.Show(e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            // These notifications describe foreground/focus transitions only.
            onFocus = delegate { switcher.Wake(); };
            foreground = SetWinEventHook(3, 3, IntPtr.Zero, onFocus, 0, 0, 2); // EVENT_SYSTEM_FOREGROUND
            focus = SetWinEventHook(0x8005, 0x8005, IntPtr.Zero, onFocus, 0, 0, 2); // EVENT_OBJECT_FOCUS
            tray.Visible = true;
            var ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            exitWait = ThreadPool.RegisterWaitForSingleObject(exit,
                delegate { ui.Post(delegate { ExitThread(); }, null); }, null, Timeout.Infinite, true);
        }

        private static Icon MakeIcon(bool pause)
        {
            using (var image = new Bitmap(48, 48))
            using (var g = Graphics.FromImage(image))
            using (var letters = new GraphicsPath())
            using (var font = new FontFamily("Bahnschrift"))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var outline = new Pen(Color.FromArgb(29, 42, 52), 5) { LineJoin = LineJoin.Round })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                letters.AddString(pause ? "II" : "EN", font, 0, 34, new PointF(24, 24), format);
                g.DrawPath(outline, letters);
                g.FillPath(pause ? Brushes.Silver : Brushes.WhiteSmoke, letters);
                IntPtr handle = image.GetHicon();
                try { using (var temp = Icon.FromHandle(handle)) return (Icon)temp.Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (foreground != IntPtr.Zero) UnhookWinEvent(foreground);
                if (focus != IntPtr.Zero) UnhookWinEvent(focus);
                switcher.Stop();
                exitWait.Unregister(null);
                exit.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                normal.Dispose();
                paused.Dispose();
            }
            base.Dispose(disposing);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 0)
            {
                switch (args[0])
                {
                    case "--stop":
                        EventWaitHandle handle;
                        if (EventWaitHandle.TryOpenExisting(StopName, out handle))
                            using (handle) handle.Set();
                        return 0;
                    case "--enable-startup":
                    case "--disable-startup":
                        try { Startup.Set(args[0] == "--enable-startup"); return 0; }
                        catch (Exception) { return 1; }
                    default: return 2;
                }
            }
            bool first;
            using (var mutex = new Mutex(true, Single, out first))
            {
                if (!first) return 0;
                try
                {
                    SetProcessDpiAwarenessContext(new IntPtr(-4));
                    Application.EnableVisualStyles();
                    using (var tray = new Tray()) Application.Run(tray);
                }
                finally { mutex.ReleaseMutex(); }
            }
            return 0;
        }
    }
}
