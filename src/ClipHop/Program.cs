using System.Windows;

namespace ClipHop;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        using var instance = new Mutex(true, @"Local\ClipHop.3D4863ED-7FBD-449E-ACDC-DEBCD49B6639", out var first);
        if (!first) return;
        var target = PasteTarget.Capture();
        var app = new Application();
        app.Run(new Picker(target));
    }
}
