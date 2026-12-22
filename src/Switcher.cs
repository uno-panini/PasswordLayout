using System;
using System.Runtime.InteropServices;
using System.Threading;
using WinUIA;

namespace PasswordLayout
{
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public sealed class FocusSignal : IUIAutomationFocusChangedEventHandler
    {
        private readonly AutoResetEvent changed;
        public FocusSignal(AutoResetEvent signal) { changed = signal; }
        public void HandleFocusChangedEvent(IUIAutomationElement sender)
        {
            // A callback can be stale by the time it arrives. Recheck on the MTA thread.
            changed.Set();
        }
    }

    internal sealed class Switcher
    {
        private const int UIA_IsPasswordPropertyId = 30019;
        private readonly AutoResetEvent changed = new AutoResetEvent(false);
        private readonly Thread worker;
        private volatile bool stopping, paused;
        private bool insidePassword;
        private InputTarget owner;
        private IntPtr foreground;
        private IntPtr previous, english;
        private bool shared;
        private IUIAutomation client;
        private IUIAutomationCacheRequest cache;

        public Switcher()
        {
            worker = new Thread(Run) { IsBackground = true, Name = "PasswordLayout.UIA" };
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        public bool Paused
        {
            get { return paused; }
            set { paused = value; changed.Set(); }
        }

        public void Wake() { changed.Set(); }
        public void Stop()
        {
            stopping = true;
            changed.Set();
            worker.Join(1600);
        }

        private void Run()
        {
            var signal = new FocusSignal(changed);
            while (!stopping)
            {
                bool registered = false;
                try
                {
                    client = (IUIAutomation)new CUIAutomation8();
                    var timed = (IUIAutomation2)client;
                    timed.ConnectionTimeout = 400;
                    timed.TransactionTimeout = 450;
                    // This is the entire set of properties requested. No Value/Text pattern.
                    cache = client.CreateCacheRequest();
                    cache.TreeScope = TreeScope.TreeScope_Element;
                    cache.AutomationElementMode = AutomationElementMode.AutomationElementMode_None;
                    cache.AddProperty(UIA_IsPasswordPropertyId);
                    client.AddFocusChangedEventHandler(cache, signal);
                    registered = true;
                    int followups = 2;
                    int misses = 0;
                    while (!stopping)
                    {
                        if (paused)
                        {
                            Leave(InputTarget.Current());
                            if (!stopping && paused) changed.WaitOne();
                            followups = 2;
                            continue;
                        }
                        bool valid;
                        try { valid = Check(); }
                        catch (COMException) { valid = false; }
                        catch (InvalidComObjectException) { valid = false; }
                        if (!valid) ++misses; else misses = 0;
                        if (misses >= 12) break; // e.g. a provider disconnected after sleep
                        // WinEvents and native UIA notifications wake this immediately. A short
                        // recheck handles delayed browser accessibility activation on first focus.
                        int delay = followups > 0 ? (followups == 2 ? 55 : 170)
                            : insidePassword ? 550 : 3000;
                        if (!valid && misses < 4) delay = 70;
                        if (followups > 0) followups--;
                        if (changed.WaitOne(delay)) followups = 2;
                    }
                }
                catch (COMException) { }
                catch (InvalidCastException) { }
                finally
                {
                    if (stopping) Leave(InputTarget.Current());
                    if (registered)
                    {
                        try { client.RemoveFocusChangedEventHandler(signal); }
                        catch (COMException) { }
                    }
                    if (cache != null) Marshal.ReleaseComObject(cache);
                    if (client != null) Marshal.ReleaseComObject(client);
                    cache = null;
                    client = null;
                }
                if (!stopping) changed.WaitOne(1500);
            }
        }

        private bool Check()
        {
            InputTarget current = InputTarget.Current();
            if (current == null) return false;
            if (current.Window != foreground)
            {
                foreground = current.Window;
                // In shared mode Windows can apply the outgoing thread's HKL to the
                // incoming window AFTER the focus event. Let that transfer settle.
                // Within a window, clicking or tabbing between fields has no delay.
                if (InputTarget.Shared)
                {
                    Thread.Sleep(80);
                    current = InputTarget.Current();
                    if (current == null || current.Window != foreground || stopping || paused) return false;
                }
            }
            bool password;
            IUIAutomationElement field = client.GetFocusedElementBuildCache(cache);
            if (field == null) return false;
            try { password = field.CachedIsPassword != 0; }
            finally { Marshal.ReleaseComObject(field); }
            if (!current.IsCurrent() || stopping || paused) return false;
            if (!password)
            {
                Leave(current);
                return true;
            }

            if (insidePassword && current.SameThread(owner) && current.Window == owner.Window)
            {
                // Repeated focus events must never undo a manual switch within the field.
                if (previous != IntPtr.Zero && current.Layout != english) previous = IntPtr.Zero;
                owner = current;
                return true;
            }
            if (insidePassword)
            {
                if (shared && previous != IntPtr.Zero && current.Layout == english)
                {
                    owner = current;
                    return true;
                }
                Leave(current);
            }
            IntPtr layout = current.Layout;
            if (layout == IntPtr.Zero) return false;
            owner = current;
            insidePassword = true;
            shared = InputTarget.Shared;
            if (InputTarget.IsEnglish(layout)) return true;
            english = InputTarget.English();
            if (english != IntPtr.Zero && current.Change(layout, english, true)) previous = layout;
            return true;
        }

        private void Leave(InputTarget current)
        {
            if (!insidePassword) return;
            insidePassword = false;
            if (previous != IntPtr.Zero)
            {
                // Respect the user's choice of per-window versus shared input language.
                if (current != null && (owner.SameThread(current) || shared))
                    current.Change(english, previous, true);
                else
                    owner.Change(english, previous, false);
            }
            previous = english = IntPtr.Zero;
            owner = null;
        }
    }
}
