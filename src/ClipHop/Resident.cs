using System.IO;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ClipHop;

internal sealed class Resident : IDisposable
{
    private readonly string _root = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "ClipHop");
    private readonly ClipStore _store;
    private readonly ClipboardMonitor _monitor;
    private readonly Forms.NotifyIcon _tray;
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly DispatcherTimer _prune = new() { Interval = TimeSpan.FromHours(1) };
    private readonly Task _loaded;
    private Picker? _picker;
    private bool _paused;
    private bool _fallback;
    private readonly System.Drawing.Icon _icon;

    public Resident()
    {
        Directory.CreateDirectory(_root);
        _paused = File.Exists(Path.Combine(_root, "paused"));
        _fallback = !File.Exists(Path.Combine(_root, "no-fallback"));
        _store = new(Path.Combine(_root, "History"));
        _loaded = Task.Run(_store.Load);
        _icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)!;
        _tray = new Forms.NotifyIcon { Icon = _icon, ContextMenuStrip = _menu, Visible = true };
        _monitor = new(_store, _paused, Error);
        _monitor.Saved += () => _picker?.RefreshLocal();

        _tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Open(); };
        _menu.Items.Add("ClipHop を開く", null, (_, _) => Open());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        var pause = new Forms.ToolStripMenuItem("記録を一時停止") { Checked = _paused };
        var fallback = new Forms.ToolStripMenuItem("空のときに Win + V の履歴を表示") { Checked = _fallback };
        _menu.Items.Add(pause);
        _menu.Items.Add(fallback);
        pause.Click += (_, _) =>
        {
            if (!Flag("paused", !_paused)) return;
            _paused = pause.Checked = !_paused;
            _monitor.Pause(_paused);
            UpdateStatus();
        };
        fallback.Click += (_, _) =>
        {
            if (Flag("no-fallback", _fallback)) _fallback = fallback.Checked = !_fallback;
        };
        _menu.Items.Add("ClipHop の履歴をすべて削除…", null, async (_, _) =>
        {
            if (MessageBox.Show("ClipHop に保存した履歴をすべて削除しますか？\nWindows の履歴は残ります。空のときの Win + V 表示はオフになります。",
                "ClipHop", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                await _loaded;
                if (!Flag("no-fallback", true)) return;
                _fallback = fallback.Checked = false;
                await _monitor.ClearAsync();
                _picker?.Close();
                UpdateStatus();
            }
            catch (Exception) { Error("一部の履歴を削除できませんでした。"); }
        });
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("終了（次のログインまたは手動起動まで）", null, (_, _) => Quit());
        _prune.Tick += async (_, _) =>
        {
            try { await _loaded; await Task.Run(_store.Prune); }
            catch (Exception) { Error("古い履歴を整理できませんでした。"); }
        };
        _prune.Start();
        UpdateStatus();
    }

    private void UpdateStatus() => _tray.Text = _paused ? "ClipHop • 記録を一時停止中" : "ClipHop • クリップボードを記録中";

    private bool Flag(string name, bool enabled)
    {
        try
        {
            var file = Path.Combine(_root, name);
            if (enabled) File.WriteAllText(file, "1");
            else File.Delete(file);
            return true;
        }
        catch (Exception) { Error("設定を保存できませんでした。"); return false; }
    }

    private void Error(string message) => _tray.ShowBalloonTip(4000, "ClipHop", message, Forms.ToolTipIcon.Warning);

    public async void Quit()
    {
        await _monitor.Pending;
        Program.ExitForSession();
    }

    public void Open()
    {
        if (_picker != null) { _picker.Activate(); return; }
        var target = PasteTarget.Capture();
        _picker = new Picker(target, store: _store, loaded: Task.WhenAll(_loaded, _monitor.Pending),
            fallback: _fallback && !_paused, paused: _paused);
        _picker.Closed += (_, _) => _picker = null;
        _picker.Show();
        _picker?.Activate();
    }

    public void Dispose()
    {
        _prune.Stop();
        _monitor.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}
