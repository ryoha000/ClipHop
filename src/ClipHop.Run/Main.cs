using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Wox.Plugin;

namespace ClipHop.Run;

public sealed class Main : IPlugin
{
    public static string PluginID => "E79958A5301D410D95D568B0BCB4D51C";
    public string Name => "ClipHop";
    public string Description => "ClipHop でクリップボード履歴を開きます";

    private PluginInitContext _context = null!;

    public void Init(PluginInitContext context) => _context = context;

    // Keep clipboard content completely out of Run's results and search history.
    public List<Result> Query(Query query) =>
    [
        new Result
        {
            Title = Name,
            SubTitle = "クリップボード履歴から貼り付け",
            IcoPath = "ClipHop.png",
            Action = _ => Launch()
        }
    ];

    private bool Launch()
    {
        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "ClipHop", "ClipHop.exe");
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })?.Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            _context.API.ShowMsg(Name, "ClipHop を起動できません。再インストールしてください。");
            return false;
        }
    }
}
