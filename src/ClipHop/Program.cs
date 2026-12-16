using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Microsoft.Win32;

namespace ClipHop;

internal static class Program
{
    private const string Instance = @"Local\ClipHop.3D4863ED-7FBD-449E-ACDC-DEBCD49B6639";
    private const string Show = Instance + ".Show";
    private const string Quit = Instance + ".Quit";
    private const string TaskName = "ClipHop - Clipboard History";
    private const string ExitFlag = "ClipHop_ExitRequested";

    internal static void ExitForSession()
    {
        using var session = Registry.CurrentUser.OpenSubKey("Volatile Environment", writable: true);
        session?.SetValue(ExitFlag, 1);
        Application.Current.Shutdown();
    }

    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int pid);

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--quit"]) return Signal(Quit) ? 0 : 1;
        bool background = args is ["--background"];
        // HKCU's volatile environment is recreated at login. Explicit Quit takes
        // precedence over scheduled recovery until manual launch or the next login.
        using (var session = Registry.CurrentUser.OpenSubKey("Volatile Environment", writable: !background))
        {
            if (background && session?.GetValue(ExitFlag) is 1) return 0;
            if (!background) session?.DeleteValue(ExitFlag, false);
        }
        if (!background && (Signal(Show) || StartInstalledTask())) return 0;
        using var instance = new Mutex(true, Instance, out var first);
        if (!first)
        {
            if (!background) WaitAndShow();
            return 0;
        }

        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, Show);
        using var quit = new EventWaitHandle(false, EventResetMode.AutoReset, Quit);
        Forms.WindowsFormsSynchronizationContext.AutoInstall = false;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Resident? resident = null;
        var onOpen = ThreadPool.RegisterWaitForSingleObject(show,
            (_, _) => app.Dispatcher.InvokeAsync(() => resident?.Open()), null, -1, false);
        var onExit = ThreadPool.RegisterWaitForSingleObject(quit,
            (_, _) => app.Dispatcher.InvokeAsync(() => resident?.Quit()), null, -1, true);
        app.Startup += (_, _) =>
        {
            resident = new Resident();
            if (!background) resident.Open();
        };
        try { return app.Run(); }
        finally
        {
            onOpen.Unregister(null);
            onExit.Unregister(null);
            resident?.Dispose();
        }
    }

    private static bool Signal(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var channel)) return false;
        using (channel)
        {
            if (name == Show)
            {
                using var self = Process.GetCurrentProcess();
                foreach (var p in Process.GetProcessesByName(self.ProcessName))
                {
                    using (p)
                    {
                        try
                        {
                            if (p.Id != self.Id && p.SessionId == self.SessionId &&
                                string.Equals(p.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                                AllowSetForegroundWindow(p.Id);
                        }
                        catch (Exception) { } // Instance was closing.
                    }
                }
            }
            return channel.Set();
        }
    }

    private static bool WaitAndShow()
    {
        for (int retry = 0; retry < 60; retry++)
        {
            Thread.Sleep(40);
            if (Signal(Show)) return true;
        }
        return false;
    }

    private static bool StartInstalledTask()
    {
        try
        {
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
            scheduler.Connect();
            dynamic task = scheduler.GetFolder(@"\").GetTask(TaskName);
            if (!task.Enabled || !string.Equals((string)task.Definition.Actions.Item(1).Path,
                Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return false;
            task.Run(null);
            return WaitAndShow();
        }
        catch (Exception) { return false; } // Standalone build or Task Scheduler unavailable.
    }
}
