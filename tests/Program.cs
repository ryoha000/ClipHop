using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipHop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application();
        if (args.Contains("--history"))
        {
            app.Startup += async (_, _) =>
            {
                var (items, message) = await History.ReadAsync();
                Console.WriteLine($"Entries={items.Count}, images={items.Count(i => i.Thumbnail != null)}, " +
                    $"sorted={items.SequenceEqual(items.OrderByDescending(i => i.Timestamp))} {message}");
                app.Shutdown();
            };
            return app.Run();
        }

        var now = new DateTimeOffset(DateTime.Today.AddHours(14).AddMinutes(32).AddSeconds(8));
        var picker = new Picker(default, preview: true);
        picker.Present([], "Empty");
        picker.Move(1);
        Check(picker.Items.SelectedIndex == -1, "Empty list");
        Check(Entry.Text("  A\r\n  B\tC", now).Title == "A B C", "Whitespace normalization");
        Check(Entry.Text(new string('x', 10000), now).Title.Length <= 401, "Bounded preview");
        Check(Entry.Text("a", now).Time == "14:32:08", "Time today");
        Check(Entry.Text("a", now.AddDays(-1)).Time.Contains('/'), "Date for older copies");
        Check(!default(PasteTarget).IsValid, "Never paste without a destination");

        List<Entry> samples =
        [
            Entry.Text("明日の打ち合わせは 10 時から、第 2 会議室でお願いします。", now),
            new("画像", "1280 × 720 px", now.AddSeconds(-26), Landscape()),
            Entry.Text("https://github.com/ryoha000/ClipHop", now.AddMinutes(-3)),
            Entry.Text("dotnet build ClipHop.slnx -c Release", now.AddMinutes(-12)),
            Entry.Text("リリース前の確認項目\n・キーボード操作\n・画像の貼り付け\n・複数のモニターを接続した場合の表示位置", now.AddMinutes(-23)),
            Entry.Text("design-notes.md", now.AddMinutes(-50))
        ];
        picker.Present(samples, "");
        Check(picker.Items.SelectedIndex == 0, "Newest selected");
        picker.Move(-1);
        Check(picker.Items.SelectedIndex == 0, "Top boundary");
        picker.Move(20);
        Check(picker.Items.SelectedIndex == samples.Count - 1, "Bottom boundary");
        picker.Move(-4);
        Check(picker.Items.SelectedIndex == 1, "Previous item");

        if (args is ["--preview", var path])
        {
            var view = picker.PanelRoot;
            var size = new Size(picker.Width, picker.Height);
            view.Measure(size);
            view.Arrange(new Rect(size));
            view.UpdateLayout();
            var image = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
            image.Render(view);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var file = File.Create(path);
            encoder.Save(file);
        }
        Console.WriteLine("All checks passed.");
        return 0;
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }

    private static DrawingImage Landscape()
    {
        var art = new DrawingGroup();
        using (var g = art.Open())
        {
            g.DrawRectangle(new LinearGradientBrush(Colors.SlateBlue, Colors.LightSalmon, 90), null, new Rect(0, 0, 128, 72));
            g.DrawEllipse(Brushes.LemonChiffon, null, new Point(88, 28), 14, 14);
            g.DrawGeometry(Brushes.DarkSlateBlue, null, Geometry.Parse("M0 53 L34 25 L78 59 L111 32 L128 43 V72 H0 Z"));
            g.DrawGeometry(Brushes.MidnightBlue, null, Geometry.Parse("M0 64 L39 46 L68 62 L107 49 L128 55 V72 H0 Z"));
        }
        return new DrawingImage(art);
    }
}
