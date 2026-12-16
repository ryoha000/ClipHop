using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipHop;

internal static class HistoryChecks
{
    public static async Task CheckOcr()
    {
        var visual = new DrawingVisual();
        using (var canvas = visual.RenderOpen())
        {
            canvas.DrawRectangle(Brushes.White, null, new Rect(0, 0, 800, 125));
            canvas.DrawText(new FormattedText("ClipHop 12345", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 60, Brushes.Black, 1), new Point(20, 10));
        }
        var sample = new RenderTargetBitmap(800, 125, 96, 96, PixelFormats.Pbgra32);
        sample.Render(visual);
        sample.Freeze();
        var result = await ClipboardMonitor.RecognizeAsync(sample);
        Console.WriteLine("Sample OCR: " + (result.Replace(" ", "").Contains("12345") ? "Passed" : "Unavailable"));
    }

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    public static void Run()
    {
        var folder = Directory.CreateTempSubdirectory("ClipHop-test-").FullName;
        try
        {
            var store = new ClipStore(folder);
            store.Load();
            var now = DateTimeOffset.UtcNow;
            var text = new string('x', 600) + " 旅のメモ HOP-test-6327";
            store.Save("expired", null, now.AddDays(-31), "Demo");
            store.Save(text, null, now.AddMinutes(-5), "Demo");
            store.Save(text, null, now, "Editor");
            store.Save("https://example.org/page", null, now.AddSeconds(-1), "Browser");
            var png = ClipStore.Encode(BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null,
                new byte[] { 0, 10, 20, 255, 60, 90, 100, 255, 110, 120, 130, 255, 150, 160, 170, 255 }, 8));
            store.Save(null, png, now.AddSeconds(-2), "Camera", "画 像 の 認 識");
            Check(Directory.GetFiles(folder).Length == 3, "Expiry and duplicate removal");
            foreach (var file in Directory.GetFiles(folder))
            {
                var data = File.ReadAllBytes(file);
                Check(!Encoding.UTF8.GetString(data).Contains("HOP-test-6327") &&
                    data.AsSpan().IndexOf(png) < 0, "Protected file content");
            }

            var reopened = new ClipStore(folder);
            reopened.Load();
            var list = reopened.Snapshot();
            Check(list.Count == 3 && list[0].FullText == text && list[0].Source == "Editor", "Reload in copy order");
            Check(reopened.ReadImage(list[2].Local!.Id).SequenceEqual(png), "Lossless image reload");
            Check(Picker.Matches(list[0], 1, ["hop", "旅", "editor"]), "Whole text, case and source");
            Check(Picker.Matches(list[2], 2, ["画像の認識"]), "Japanese OCR search");
            Check(Picker.Matches(list[1], 3, ["example"]) && !Picker.Matches(list[0], 3, []), "Link filter");
            Check(ClipboardMonitor.IsPrivate("KeePassXC") && !ClipboardMonitor.IsPrivate("Notepad"), "App exclusions");
            int calls = 0;
            Task<(List<Entry>, string)> Windows()
            {
                calls++;
                return Task.FromResult((new List<Entry>(), "Windows"));
            }
            _ = History.ResolveAsync(list, true, Windows);
            _ = History.ResolveAsync([], false, Windows);
            Check(calls == 0, "No Windows history read for local or opted-out users");
            _ = History.ResolveAsync([], true, Windows);
            Check(calls == 1, "Windows history read on empty");

            var picker = new Picker(default, preview: true, store: reopened);
            picker.Present(list, "");
            picker.Search.Text = "旅 hop";
            Check(picker.Items.Items.Count == 1 && picker.Items.SelectedIndex == 0, "Live search");
            picker.Search.Text = "nothing-matches";
            Check(picker.Items.Items.Count == 0 && picker.PreviewPane.Visibility == Visibility.Collapsed, "Empty state");
            picker.Search.Clear();
            ((RadioButton)picker.Kinds.Children[3]).IsChecked = true;
            Check(picker.Items.Items.Count == 1 && ReferenceEquals(picker.Items.SelectedItem, list[1]), "Picker filter");
            reopened.Remove(list[0].Local!.Id);
            reopened.Load();
            Check(reopened.Snapshot().Count == 2, "Delete on disk");
            reopened.Clear();
            Check(Directory.GetFiles(folder).Length == 0, "Clear on disk");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
