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
    private bool _busy;
    private bool _active;
    private int _maxRows = 6;

    internal Picker(PasteTarget target, bool preview = false)
    {
        _target = target;
        InitializeComponent();
        if (preview) return;
        SourceInitialized += (_, _) => Place();
        Loaded += async (_, _) =>
        {
            Activate();
            Items.Focus();
            _active = true;
            try
            {
                var (entries, message) = await History.ReadAsync();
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
        Items.ItemsSource = entries;
        HidePreview();
        Count.Text = entries.Count == 0 ? "" : $"{entries.Count} 件";
        Message.Text = message;
        if (entries.Count > 0) Items.SelectedIndex = 0;
    }

    internal void Move(int offset)
    {
        if (Items.Items.Count == 0) return;
        Items.SelectedIndex = Math.Clamp(Items.SelectedIndex + offset, 0, Items.Items.Count - 1);
        Items.ScrollIntoView(Items.SelectedItem);
        if (PreviewPane.IsVisible) ShowPreview();
    }

    private void HidePreview()
    {
        PreviewPane.Visibility = Visibility.Collapsed;
        PreviewHint.Text = "プレビュー";
        PreviewImage.Source = null;
        PreviewText.Text = "";
        Height = 129 + 66 * Math.Clamp(Items.Items.Count, 2, _maxRows);
    }

    private async void ShowPreview()
    {
        if (Items.SelectedItem is not Entry entry || entry.Item == null) return;
        Height = 129 + 66 * _maxRows;
        PreviewPane.Visibility = Visibility.Visible;
        PreviewHint.Text = "一覧に戻る";
        PreviewInfo.Text = $"{Items.SelectedIndex + 1} / {Items.Items.Count}　　{entry.Detail}　　{entry.Time}";
        PreviewScroll.ScrollToTop();
        PreviewText.Text = "";
        PreviewImage.Source = entry.Thumbnail;
        try
        {
            var data = entry.Item.Content;
            if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Bitmap))
            {
                var image = await History.ImageAsync(entry.Item, 1440);
                if (StillSelected()) PreviewImage.Source = image.Thumbnail;
            }
            else if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Text))
            {
                var text = await data.GetTextAsync();
                if (StillSelected())
                    PreviewText.Text = text.Length <= 32000 ? text : text[..32000] + "\n…（プレビューはここまで）";
            }
            else PreviewText.Text = "この形式はプレビューできません";
        }
        catch (Exception)
        {
            if (StillSelected() && PreviewImage.Source == null) PreviewText.Text = "プレビューを読み込めませんでした";
        }

        bool StillSelected() => PreviewPane.IsVisible && ReferenceEquals(Items.SelectedItem, entry);
    }

    private async void OnKey(object sender, KeyEventArgs e)
    {
        if (_busy) { e.Handled = true; return; }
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
            case Key.Space:
                if (!e.IsRepeat)
                {
                    if (PreviewPane.IsVisible) HidePreview();
                    else ShowPreview();
                }
                break;
            case Key.PageDown when PreviewPane.IsVisible: PreviewScroll.PageDown(); break;
            case Key.PageUp when PreviewPane.IsVisible: PreviewScroll.PageUp(); break;
            case Key.Escape:
                if (PreviewPane.IsVisible) HidePreview();
                else Close();
                break;
            case Key.Home: Move(-Items.Items.Count); break;
            case Key.End: Move(Items.Items.Count); break;
            case Key.PageDown: Move(_maxRows); break;
            case Key.PageUp: Move(-_maxRows); break;
            default: e.Handled = PreviewPane.IsVisible; break;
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
        if (!History.Select(entry))
        {
            Present([], "この項目をコピーできませんでした。履歴を開き直してください");
            _busy = false;
            return;
        }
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
    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_active && !_busy) Close();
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
        Width = Math.Min(Width, width / scale - 16);
        _maxRows = Math.Clamp((int)((height / scale - 153) / 66), 2, 6);
        Height = 129 + 66 * _maxRows;
        SetWindowPos(hwnd, 0, work.Left + (width - (int)(Width * scale)) / 2,
            work.Top + (height - (int)(Height * scale)) / 3, 0, 0, moveOnly);
    }
}
