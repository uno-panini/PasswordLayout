using System;
using System.Diagnostics;
using System.Threading;
using PasswordLayout;
// Standalone test probe. Reads the active thread's language only; no UI Automation.
internal static class CheckLayout
{
    static string Read()
    {
        var target = InputTarget.Current();
        if (target == null) return "inactive";
        long layout = target.Layout.ToInt64();
        string lang = (layout & 65535).ToString("X4");
        string app = "other";
        try
        {
            using (var p = Process.GetProcessById((int)target.ProcessId))
            {
                if (p.ProcessName == "chrome" || p.ProcessName == "msedge" || p.ProcessName == "TestForm")
                    app = p.ProcessName + "@" + target.ProcessId;
            }
        }
        catch (ArgumentException) { }
        return app + "  HKL=" + (layout & 0xFFFFFFFFL).ToString("X8") + "  " +
            (lang == "0419" ? "RU" : lang == "0409" ? "EN" : lang);
    }

    static void Main(string[] args)
    {
        int duration = args.Length > 0 ? Int32.Parse(args[0]) : 0;
        Console.WriteLine("Thread-shared language: {0}", InputTarget.Shared);
        var watch = Stopwatch.StartNew();
        string last = null;
        do {
            string value = Read();
            if (value != last) Console.WriteLine("{0,6}ms  {1}", watch.ElapsedMilliseconds, value);
            last = value;
            if (duration > 0) Thread.Sleep(12);
        } while (watch.ElapsedMilliseconds < duration);
    }
}
