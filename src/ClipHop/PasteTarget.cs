using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ClipHop;

internal readonly record struct PasteTarget(nint Window, uint ProcessId)
{
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint id);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);

    // The native union must be as large as MOUSEINPUT, even when sending only keyboard events.
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public Payload Data;
        public Input(ushort key, bool up = false)
        {
            Type = 1;
            Data = new Payload { Key = key, Flags = up ? 2u : 0 };
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Payload
    {
        [FieldOffset(0)] public ushort Key;
        [FieldOffset(4)] public uint Flags;
        [FieldOffset(0)] public MouseInput Padding;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public nuint Extra;
    }

    public static PasteTarget Capture()
    {
        // Run starts the process just before dismissing itself. Wait for the real
        // destination to become active. Never guess from the desktop Z order.
        for (var attempt = 0; attempt < 35; attempt++)
        {
            var hwnd = GetForegroundWindow();
            if (hwnd != 0 && IsWindowVisible(hwnd))
            {
                GetWindowThreadProcessId(hwnd, out var pid);
                try
                {
                    using var process = Process.GetProcessById((int)pid);
                    var name = new StringBuilder(128);
                    GetClassName(hwnd, name, name.Capacity);
                    if (process.ProcessName is not ("PowerToys.PowerLauncher" or "StartMenuExperienceHost"
                        or "SearchHost" or "ClipHop") && name.ToString() is not
                        ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Progman" or "WorkerW"))
                        return new(hwnd, pid);
                }
                catch (ArgumentException) { }
                catch (System.ComponentModel.Win32Exception) { return default; }
            }
            Thread.Sleep(10);
        }
        return default;
    }

    public bool IsValid => Window != 0 && IsWindowVisible(Window) && !IsIconic(Window)
        && GetWindowThreadProcessId(Window, out var pid) != 0 && pid == ProcessId;

    public void Restore()
    {
        if (IsValid && GetForegroundWindow() != Window) SetForegroundWindow(Window);
    }

    public async Task<bool> TryPasteAsync()
    {
        if (!IsValid) return false;
        var sequence = GetClipboardSequenceNumber();
        Restore();
        for (int i = 0; i < 25 && GetForegroundWindow() != Window; i++) await Task.Delay(10);

        // Let the receiving control regain focus and wait for the selection key to come up.
        int[] keys = [0x0D, 0x10, 0x11, 0x12, 0x5B, 0x5C, 0x56, 0x01];
        await Task.Delay(35);
        for (int i = 0; i < 60 && keys.Any(k => GetAsyncKeyState(k) < 0); i++) await Task.Delay(10);
        if (keys.Any(k => GetAsyncKeyState(k) < 0) || !IsValid || GetForegroundWindow() != Window
            || sequence != GetClipboardSequenceNumber())
            return false;

        const ushort ctrl = 0x11, v = 0x56;
        Input[] inputs = [new(ctrl), new(v), new(v, true), new(ctrl, true)];
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }
}
