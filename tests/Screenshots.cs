using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipHop;

// Render the actual picker off-screen. Never read the system clipboard in this mode.
internal static class Screenshots
{
    private const string Note = """
        週末の撮影メモ　海沿いのローカル線

        16:20　駅前で集合
        16:45　橋を見下ろせる展望台へ
        17:10　海側から列車を撮影
        17:40　日が沈む前に港へ移動

        持ち物
        ・広角レンズと望遠レンズ
        ・予備のバッテリー
        ・小さな三脚

        帰りの電車は 18:32 発。駅の売店でレモンサイダーを買う。
        """;

    public static void Write(string destination, bool single = false)
    {
        if (!single) Directory.CreateDirectory(destination);
        var coast = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Samples", "coast.jpg")));
        var time = new DateTimeOffset(DateTime.Today.AddHours(18).AddMinutes(24).AddSeconds(12));
        var picker = new Picker(default, preview: true);
        picker.Present([
            Entry.Text(Note, time),
            new("画像", $"{coast.PixelWidth} × {coast.PixelHeight} px", time.AddSeconds(-27), coast),
            Entry.Text("https://github.com/ryoha000/ClipHop", time.AddMinutes(-2)),
            Entry.Text("次の電車は 18:32 発です。", time.AddMinutes(-8)),
            new("画像", "720 × 1280 px", time.AddMinutes(-13), Program.Portrait()),
            Entry.Text("#89EED2", time.AddMinutes(-29)),
            Entry.Text("ffmpeg -i coast.mov -frames:v 1 still.png", time.AddMinutes(-36))
        ], "");

        var view = picker.PanelRoot;
        void Layout()
        {
            var size = new Size(picker.Width, picker.Height);
            view.Measure(size);
            view.Arrange(new Rect(size));
            view.UpdateLayout();
        }

        void Save(string file)
        {
            Layout();
            var image = new RenderTargetBitmap((int)picker.Width, (int)picker.Height, 96, 96, PixelFormats.Pbgra32);
            image.Render(view);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var output = File.Create(single ? destination : Path.Combine(destination, file));
            encoder.Save(output);
        }

        picker.Move(1);
        Save("preview.png");
        if (single) return;

        picker.Move(-1);
        // A mock Entry has no WinRT payload. Supply the full text for its detail pane.
        picker.PreviewText.Text = Note;
        Save("text.png");

        picker.Move(1);
        picker.ToggleExpanded();
        picker.Width = 1440;
        picker.Height = 824;
        Layout();
        picker.SetZoom(1.95, new Point(picker.ImageHost.ActualWidth * 0.16, picker.ImageHost.ActualHeight * 0.44));
        Save("zoom.png");
    }
}
