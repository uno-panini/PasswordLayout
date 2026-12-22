using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace PasswordLayout
{
    // The target of an input-language request is an application thread, not our own.
    internal sealed class InputTarget
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct GuiInfo
        {
            public int Size, Flags;
            public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint threadId, ref GuiInfo info);
        [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint threadId);
        [DllImport("user32.dll")] private static extern int GetKeyboardLayoutList(int count, [Out] IntPtr[] layouts);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wparam, IntPtr lparam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SystemParametersInfo(uint action, uint param, out int result, uint flags);

        private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
        private const uint SPI_GETTHREADLOCALINPUTSETTINGS = 0x104e;
        public readonly IntPtr Window, Focus;
        public readonly uint ThreadId, ProcessId;

        private InputTarget(IntPtr hwnd, IntPtr focus)
        {
            Window = hwnd;
            Focus = focus != IntPtr.Zero ? focus : hwnd;
            ThreadId = GetWindowThreadProcessId(Focus, out ProcessId);
        }

        public static InputTarget Current()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return null;
            uint pid;
            uint thread = GetWindowThreadProcessId(hwnd, out pid);
            if (thread == 0) return null;
            var info = new GuiInfo { Size = Marshal.SizeOf(typeof(GuiInfo)) };
            if (!GetGUIThreadInfo(thread, ref info) || hwnd != GetForegroundWindow()) return null;
            var result = new InputTarget(hwnd, info.Focus);
            return result.ThreadId == 0 ? null : result;
        }

        public bool IsCurrent()
        {
            var now = Current();
            return now != null && Window == now.Window && Focus == now.Focus &&
                ProcessId == now.ProcessId && ThreadId == now.ThreadId;
        }

        public bool SameThread(InputTarget other)
        {
            return other != null && other.ThreadId == ThreadId && other.ProcessId == ProcessId;
        }

        public IntPtr Layout { get { return GetKeyboardLayout(ThreadId); } }
        public static bool Shared
        {
            get
            {
                int local;
                return SystemParametersInfo(SPI_GETTHREADLOCALINPUTSETTINGS, 0, out local, 0) && local == 0;
            }
        }

        public static bool IsEnglish(IntPtr layout)
        {
            return (layout.ToInt64() & 0x3ff) == 9;
        }

        public static IntPtr English()
        {
            int n = GetKeyboardLayoutList(0, null);
            if (n <= 0) return IntPtr.Zero;
            var list = new IntPtr[n];
            n = GetKeyboardLayoutList(n, list);
            IntPtr fallback = IntPtr.Zero;
            for (int i = 0; i < n; ++i)
            {
                if ((list[i].ToInt64() & 0xffff) == 0x0409) return list[i];
                if (IsEnglish(list[i])) fallback = list[i];
            }
            return fallback;
        }

        private bool BelongsToThread(IntPtr hwnd)
        {
            uint pid;
            return GetWindowThreadProcessId(hwnd, out pid) == ThreadId && pid == ProcessId;
        }

        // Only ask the target window to switch a layout already installed in Windows.
        // Never simulate shortcuts, alter the default input settings or attach threads.
        public bool Change(IntPtr from, IntPtr to, bool foregroundOnly)
        {
            if (from == IntPtr.Zero || to == IntPtr.Zero || from == to) return false;
            IntPtr[] targets = Window == Focus ? new[] { Focus } : new[] { Focus, Window };
            foreach (IntPtr target in targets)
            {
                if (!BelongsToThread(target)) continue;
                if (foregroundOnly && !IsCurrent()) return false;
                if (Layout != from) return Layout == to;
                if (!PostMessage(target, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, to)) continue;
                // This message is asynchronous. Check the target HKL, never the tray's HKL.
                for (int i = 0; i < 6; i++)
                {
                    if (Layout != from) return Layout == to;
                    Thread.Sleep(i < 3 ? 2 : 8);
                }
                if (Layout == to) return true;
            }
            return false;
        }
    }
}
