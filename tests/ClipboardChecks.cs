using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipHop;

internal static class ClipboardChecks
{
    // Exercise the same capture and restore path with local WPF data objects. No
    // system clipboard reads or writes, even when the user copies during a test.
    public static async Task Verify()
    {
        var folder = Directory.CreateTempSubdirectory("ClipHop-capture-").FullName;
        try
        {
            var store = new ClipStore(folder);
            store.Load();
            using var monitor = new ClipboardMonitor(store, false, Console.Error.WriteLine, listen: false);
            async Task Copy(DataObject data, int count, string app = "Test")
            {
                monitor.Capture(data, app, DateTimeOffset.Now);
                await monitor.Pending;
                if (store.Snapshot().Count != count)
                    throw new InvalidOperationException($"Expected {count} items, found {store.Snapshot().Count}");
            }

            var text = new DataObject();
            text.SetText("ClipHop 記録テスト");
            await Copy(text, 0, "KeePassXC");
            monitor.Pause(true);
            await Copy(text, 0);
            monitor.Pause(false);
            await Copy(text, 1);
            var excluded = new DataObject();
            excluded.SetText("private");
            excluded.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]), false);
            await Copy(excluded, 1);
            var pixels = Enumerable.Repeat((byte)170, 64).ToArray();
            var image = new DataObject();
            image.SetImage(BitmapSource.Create(4, 4, 96, 96, PixelFormats.Bgra32, null, pixels, 16));
            await Copy(image, 2);
            store.Load();
            var list = store.Snapshot();
            var photo = list[0].Local!;
            var restoredImage = ClipboardMonitor.Prepare(photo, store.ReadImage(photo.Id));
            var restoredText = ClipboardMonitor.Prepare(list[1].Local!, null);
            if (restoredImage.GetImage()?.PixelWidth != 4 || restoredText.GetText() != text.GetText())
                throw new InvalidOperationException("Clipboard data round-trip failed");
            await Copy(restoredImage, 2);
            await Copy(restoredText, 2);
            if (store.Snapshot()[0] != list[0]) throw new InvalidOperationException("Recaptured own paste");

            var picker = new Picker(default, preview: true, store: store);
            picker.Present(list, "");
            await picker.PreviewReady;
            if (picker.PreviewImage.Source is not BitmapSource { PixelWidth: 4 } ||
                ReferenceEquals(list[0].Thumbnail, picker.PreviewImage.Source))
                throw new InvalidOperationException("Local image preview");
            await picker.EditAsync();
            if (!picker.Editing || picker.Editor.Sheet.Width != 4) throw new Exception("Edit local original");
            picker.Editor.Sheet.Begin(new Point(2, 2));
            picker.Editor.Sheet.Finish(new Point(2, 2));
            picker.BackToList();
            if (picker.Editing || !store.Snapshot().SequenceEqual(list) || picker.Editor.Sheet.CanUndo)
                throw new Exception("Discard local edits");
            picker.Search.Text = "記録";
            if (picker.PreviewText.Text != text.GetText()) throw new InvalidOperationException("Search and preview");
            // Also exercise the production Loaded/Deactivated hooks without
            // bringing a real clipboard item onto the user's screen.
            var live = new Picker(default, store: store, fallback: false) { Opacity = 0, ShowActivated = false };
            live.Show();
            await Task.Delay(170);
            if (live.Items.Items.Count != 2) throw new InvalidOperationException("Resident picker load");
            live.Close();
            await monitor.ClearAsync();
            if (store.Snapshot().Count != 0) throw new InvalidOperationException("Clear failed");

            // Win+Shift+S offers a PNG along with a bitmap. The PNG is decoded
            // on this STA, then encoded on a worker that cannot access its decoder.
            var screenshot = new DataObject();
            screenshot.SetImage(image.GetImage()!);
            var sample = Enumerable.Range(0, 321 * 201)
                .SelectMany(i => new byte[] { (byte)i, 90, 120, 255 }).ToArray();
            var source = BitmapSource.Create(321, 201, 96, 96, PixelFormats.Bgra32, null, sample, 321 * 4);
            screenshot.SetData("PNG", new MemoryStream(ClipStore.Encode(source)), false);
            screenshot.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(1)), false);
            screenshot.SetData("CanUploadToCloudClipboard", new MemoryStream(new byte[4]), false);
            await Copy(screenshot, 1, "SnippingTool");
            store.Load();
            var saved = store.Snapshot().Single().Local!;
            if (saved.Width != 321 || saved.Height != 201 || saved.Source != "SnippingTool")
                throw new InvalidOperationException("Snipping Tool PNG was not saved");
            var restored = ClipStore.Decode(store.ReadImage(saved.Id));
            var actual = new byte[sample.Length];
            restored.CopyPixels(actual, 321 * 4, 0);
            if (!actual.SequenceEqual(sample)) throw new InvalidOperationException("Screenshot pixels changed");
            await monitor.ClearAsync();
            Console.WriteLine("Clipboard data checks passed.");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
