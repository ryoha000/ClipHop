using System.Windows;
using System.Windows.Media.Imaging;

namespace ClipHop;

public partial class Picker
{
    private bool _expandedForEdit;
    private bool _refreshAfterEdit;
    internal bool Editing => Editor.Visibility == Visibility.Visible;

    private async void OnEdit(object sender, RoutedEventArgs e) => await EditAsync();

    internal async Task EditAsync()
    {
        if (_busy || Editing || Items.SelectedItem is not Entry { IsImage: true } entry) return;
        _busy = true;
        Browser.IsEnabled = false;
        try
        {
            BitmapSource? image = entry switch
            {
                { Local: { } clip } when _store != null =>
                    await Task.Run(() => ClipStore.Decode(_store.ReadImage(clip.Id))),
                { Item: { } item } => (await History.ImageAsync(item, null)).Thumbnail as BitmapSource,
                _ => entry.Thumbnail as BitmapSource
            };
            if (_active && !IsActive) { Close(); return; }
            if (image == null) throw new InvalidOperationException();
            _expandedForEdit = !_expanded;
            if (_expandedForEdit) ToggleExpanded();
            Browser.Visibility = Visibility.Collapsed;
            Editor.Visibility = Visibility.Visible;
            Editor.Start(image);
        }
        catch (Exception)
        {
            PreviewInfo.Text = "元画像を開けませんでした。編集は2,500万画素までです。";
        }
        finally
        {
            Browser.IsEnabled = true;
            _busy = false;
        }
    }

    internal void BackToList()
    {
        if (_busy) return;
        Editor.Sheet.SetImage(null);
        Editor.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
        if (_expandedForEdit) ToggleExpanded();
        if (_refreshAfterEdit && _store != null)
        {
            _refreshAfterEdit = false;
            var previous = Items.SelectedItem as Entry;
            _all = _store.Snapshot();
            Placeholder.Text = "履歴を検索";
            Filter(previous);
        }
        FocusList();
    }

    private async void ExportMarkup(bool copyOnly)
    {
        if (_busy || !IsActive || Editor.Sheet.DrawingNow) return;
        _busy = true;
        Editor.IsEnabled = false;
        Editor.Status.Text = "画像を作成中…";
        try
        {
            var image = Editor.Sheet.RenderImage();
            var png = await Task.Run(() => ClipStore.Encode(image));
            if (!IsActive) throw new InvalidOperationException();
            Clipboard.SetDataObject(ClipboardMonitor.PrepareImage(image, png), true);
        }
        catch (Exception)
        {
            Editor.Status.Text = "コピーできませんでした。もう一度お試しください。";
            Editor.IsEnabled = true;
            _busy = false;
            return;
        }
        Editor.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
        await FinishAsync(copyOnly);
    }
}
