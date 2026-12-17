using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClipHop;

public partial class Picker : Window
{
    private readonly PasteTarget _target;
    private readonly ClipStore? _store;
    private bool _busy;
    private bool _active;
    private int PageRows => Math.Max(1, (int)((ActualHeight - 131) / 74));

    internal Picker(PasteTarget target, bool preview = false, ClipStore? store = null,
        Task? loaded = null, bool fallback = true, bool paused = false)
    {
        _target = target;
        _store = store;
        InitializeComponent();
        Editor.Back += BackToList;
        Editor.Accept += ExportMarkup;
        if (paused) Placeholder.Text = "履歴を検索（記録停止中）";
        if (preview) return;
        Closed += (_, _) => ++_selection;
        SourceInitialized += (_, _) => Place();
        Loaded += async (_, _) =>
        {
            Activate();
            Items.Focus();
            _active = true;
            try
            {
                if (loaded != null) await loaded;
                var (entries, message) = await History.ResolveAsync(store?.Snapshot() ?? [], fallback, History.ReadAsync);
                if ((entries.Count == 0 || entries[0].Item != null) && store?.Snapshot() is { Count: > 0 } fresh)
                    entries = fresh;
                if (entries.Count > 0 && entries[0].Item != null) Placeholder.Text = "Win + V の履歴を検索";
                if (IsVisible) Present(entries, message);
            }
            catch (Exception)
            {
                if (IsVisible) Present([], "履歴を読み込めませんでした。もう一度開いてください");
            }
        };
    }

    internal void Present(List<Entry> entries, string message)
    {
        if (_expanded) ToggleExpanded();
        _all = entries;
        _empty = message;
        _ready = true;
        Filter();
    }

    internal void Move(int offset)
    {
        if (Items.Items.Count == 0) return;
        Items.SelectedIndex = Math.Clamp(Items.SelectedIndex + offset, 0, Items.Items.Count - 1);
        Items.ScrollIntoView(Items.SelectedItem);
    }

    private int _selection;
    internal Task PreviewReady { get; private set; } = Task.CompletedTask;

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ++_selection;
        if (Items.SelectedItem is Entry entry)
            PreviewReady = LoadPreviewAsync(entry, _selection);
    }

    private async Task LoadPreviewAsync(Entry entry, int selection)
    {
        PreviewPane.Visibility = Visibility.Visible;
        PreviewInfo.Text = $"{Items.SelectedIndex + 1} / {Items.Items.Count}　  {entry.Detail}　  {entry.Time}　  {entry.Source}";
        PreviewScroll.ScrollToTop();
        PreviewText.Text = "";
        PreviewImage.Source = entry.Thumbnail;
        ResetZoom();
        ShowImage(entry.Thumbnail != null);
        try
        {
            if (entry.Item == null)
            {
                if (entry.Local is { Image: true } local && _store != null)
                {
                    await Task.Delay(45);
                    if (selection != _selection) return;
                    var image = await Task.Run(() => ClipStore.Resize(ClipStore.Decode(_store.ReadImage(local.Id)), 4096));
                    if (selection == _selection) PreviewImage.Source = image;
                }
                else if (!entry.IsImage)
                {
                    var text = entry.FullText ?? entry.Title;
                    PreviewText.Text = text.Length <= 32000 ? text : text[..32000] + "\n…（プレビューはここまで）";
                }
                return;
            }
            var data = entry.Item.Content;
            if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Bitmap))
            {
                // Skip costly decodes for rows passed over during a key repeat.
                await Task.Delay(45);
                if (selection != _selection) return;
                var image = await History.ImageAsync(entry.Item, 4096);
                if (selection != _selection) return;
                PreviewImage.Source = image.Thumbnail;
                ShowImage(true);
            }
            else if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Text))
            {
                var text = await data.GetTextAsync();
                if (selection == _selection)
                    PreviewText.Text = text.Length <= 32000 ? text : text[..32000] + "\n…（プレビューはここまで）";
            }
            else PreviewText.Text = "この形式はプレビューできません";
        }
        catch (Exception)
        {
            if (selection == _selection && PreviewImage.Source == null)
                PreviewText.Text = "プレビューを読み込めませんでした";
        }
    }

    private void ShowImage(bool image)
    {
        PreviewScroll.Visibility = image ? Visibility.Collapsed : Visibility.Visible;
        ImageHost.Visibility = image ? Visibility.Visible : Visibility.Collapsed;
        EditButton.Visibility = ImageHost.Visibility;
        ZoomKeys.Visibility = image && Width >= 850 ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool _expanded;
    private RectPx _normalBounds;

    private void OnExpand(object sender, RoutedEventArgs e) => ToggleExpanded();

    internal void ToggleExpanded()
    {
        if (!_expanded && Items.SelectedItem == null) return;
        _expanded = !_expanded;
        ListColumn.Width = _expanded ? new GridLength(0) : new GridLength(37, GridUnitType.Star);
        Items.Visibility = _expanded ? Visibility.Hidden : Visibility.Visible;
        if (_expanded) PreviewPane.Focus();
        PreviewHint.Text = _expanded ? "一覧に戻る" : "拡大表示";
        EscapeHint.Text = _expanded ? "戻る" : "閉じる";
        ResetZoom();
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != 0)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (_expanded && GetWindowRect(hwnd, out _normalBounds)
                && GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref info))
            {
                var work = info.Work;
                var x = (work.Right - work.Left) / 25;
                var y = (work.Bottom - work.Top) / 25;
                SetWindowPos(hwnd, 0, work.Left + x, work.Top + y,
                    work.Right - work.Left - 2 * x, work.Bottom - work.Top - 2 * y, 0x14);
            }
            else if (!_expanded && _normalBounds.Right > _normalBounds.Left)
            {
                var b = _normalBounds;
                SetWindowPos(hwnd, 0, b.Left, b.Top, b.Right - b.Left, b.Bottom - b.Top, 0x14);
            }
        }
        if (!_expanded && Items.SelectedItem != null)
        {
            Items.Focus();
            Items.ScrollIntoView(Items.SelectedItem);
        }
    }

    private async void OnKey(object sender, KeyEventArgs e)
    {
        if (_busy) { e.Handled = true; return; }
        if (Editing) { Editor.HandleKey(e); return; }
        if (e.Key == Key.ImeProcessed) return;
        if (SearchKey(e)) { e.Handled = true; return; }
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            await AcceptAsync(copyOnly: true);
            return;
        }
        if (Search.IsKeyboardFocused && e.Key is not (Key.Up or Key.Down or Key.Enter or Key.Escape)
            && !(e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control && Search.SelectionLength == 0)) return;
        if (ZoomScale.ScaleX > 1 && Keyboard.Modifiers == ModifierKeys.Control)
        {
            var step = Math.Max(40, Math.Min(ImageHost.ActualWidth, ImageHost.ActualHeight) / 5);
            var delta = e.Key switch
            {
                Key.Left => new Vector(step, 0),
                Key.Right => new Vector(-step, 0),
                Key.Up => new Vector(0, step),
                Key.Down => new Vector(0, -step),
                _ => default
            };
            if (delta != default)
            {
                ClampPan(PanOffset.X + delta.X, PanOffset.Y + delta.Y);
                e.Handled = true;
                return;
            }
        }
        if (PreviewImage.Source != null &&
            (Keyboard.Modifiers & ~(ModifierKeys.Shift | ModifierKeys.Control)) == 0)
        {
            switch (e.Key)
            {
                case Key.Add: case Key.OemPlus: SetZoom(ZoomScale.ScaleX * 1.25); e.Handled = true; return;
                case Key.Subtract: case Key.OemMinus: SetZoom(ZoomScale.ScaleX / 1.25); e.Handled = true; return;
                case Key.D0: case Key.NumPad0: ResetZoom(); e.Handled = true; return;
            }
        }
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            await AcceptAsync(copyOnly: true);
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Up: case Key.W: Move(-1); break;
            case Key.Down: case Key.S: Move(1); break;
            case Key.Enter: if (!e.IsRepeat) await AcceptAsync(); break;
            case Key.E when Items.SelectedItem is Entry { IsImage: true }:
                if (!e.IsRepeat) await EditAsync();
                break;
            case Key.Space:
                if (!e.IsRepeat) ToggleExpanded();
                break;
            case Key.PageDown when _expanded: PreviewScroll.PageDown(); break;
            case Key.PageUp when _expanded: PreviewScroll.PageUp(); break;
            case Key.Escape:
                if (_expanded) ToggleExpanded();
                else Close();
                break;
            case Key.Home: Move(-Items.Items.Count); break;
            case Key.End: Move(Items.Items.Count); break;
            case Key.PageDown: Move(PageRows); break;
            case Key.PageUp: Move(-PageRows); break;
            default: e.Handled = _expanded; break;
        }
    }

    private async void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left &&
            ItemsControl.ContainerFromElement(Items, e.OriginalSource as DependencyObject) is ListBoxItem)
            await AcceptAsync();
    }

    private async Task AcceptAsync(bool copyOnly = false)
    {
        if (_busy || Items.SelectedItem is not Entry entry || !IsActive) return;
        _busy = true;
        bool selected;
        try
        {
            if (entry.Local is { } local && _store != null)
            {
                var png = local.Image ? await Task.Run(() => _store.ReadImage(local.Id)) : null;
                selected = IsActive && ClipboardMonitor.Restore(local, png);
            }
            else selected = History.Select(entry);
        }
        catch (Exception) { selected = false; }
        if (!selected)
        {
            Present([], "この項目をコピーできませんでした。履歴を開き直してください");
            _busy = false;
            return;
        }
        await FinishAsync(copyOnly);
    }

    private async Task FinishAsync(bool copyOnly)
    {
        if (IsActive)
        {
            if (copyOnly) _target.Restore();
            else if (!await _target.TryPasteAsync())
            {
                Present([], "コピーしました。貼り付け先で Ctrl + V を押してください");
                await Task.Delay(1450);
            }
        }
        Close();
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Destroying an active HWND sends WM_ACTIVATE while WPF is already closing it.
        _active = false;
        base.OnClosing(e);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_active && !_busy && IsVisible && !(Editing && Editor.Sheet.CanUndo)) Close();
    }

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectPx { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public RectPx Screen, Work; public int Flags; }
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint window, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out RectPx bounds);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after,
        int x, int y, int width, int height, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int val, int size);

    private void Place()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int round = 2, dark = 1;
        DwmSetWindowAttribute(hwnd, 33, ref round, 4);
        DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(_target.Window, 1), ref info)) return;
        var work = info.Work;
        // Move to the destination display before reading its WPF scale factor.
        const uint moveOnly = 0x15;
        SetWindowPos(hwnd, 0, work.Left, work.Top, 0, 0, moveOnly);
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int width = work.Right - work.Left, height = work.Bottom - work.Top;
        Width = Math.Min(Math.Clamp(width / scale * 0.60, 1060, 1440), width / scale - 24);
        Height = Math.Min(Math.Clamp(height / scale * 0.65, 600, 900), height / scale - 24);
        SetWindowPos(hwnd, 0, work.Left + (width - (int)(Width * scale)) / 2,
            work.Top + (height - (int)(Height * scale)) / 3, 0, 0, moveOnly);
    }
}
