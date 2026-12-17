using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using ClipHop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application();
        if (args is ["--clipboard"])
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += async (_, _) =>
            {
                try { await ClipboardChecks.Verify(); app.Shutdown(); }
                catch (Exception e) { Console.Error.WriteLine(e); app.Shutdown(1); }
            };
            return app.Run();
        }
        if (args is ["--ocr"])
        {
            app.Startup += async (_, _) => { await HistoryChecks.CheckOcr(); app.Shutdown(); };
            return app.Run();
        }
        if (args is ["--screenshots", var directory])
        {
            Screenshots.Write(directory);
            return 0;
        }
        if (args is ["--preview", var path])
        {
            Screenshots.Write(path, single: true);
            return 0;
        }
        if (args.Contains("--history"))
        {
            app.Startup += async (_, _) =>
            {
                var (items, message) = await History.ReadAsync();
                Console.WriteLine($"Entries={items.Count}, images={items.Count(i => i.Thumbnail != null)}, " +
                    $"sorted={items.SequenceEqual(items.OrderByDescending(i => i.Timestamp))} {message}");
                var test = new Picker(default, preview: true);
                test.Present(items, message);
                foreach (var image in items.Where(i => i.Thumbnail != null))
                {
                    test.Items.SelectedItem = image;
                    await test.PreviewReady;
                    Check(test.PreviewImage.Source != image.Thumbnail, "Decoded full preview");
                }
                if (items.Any(i => i.Thumbnail != null) && items.Any(i => i.Thumbnail == null))
                {
                    test.Items.SelectedItem = items.First(i => i.Thumbnail != null);
                    var stale = test.PreviewReady;
                    test.Items.SelectedItem = items.First(i => i.Thumbnail == null);
                    await Task.WhenAll(stale, test.PreviewReady);
                    Check(test.PreviewImage.Source == null, "No stale preview after rapid navigation");
                }
                Console.WriteLine("History preview checks passed.");
                app.Shutdown();
            };
            return app.Run();
        }

        HistoryChecks.Run();
        MarkupChecks.Run();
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
            new("画像", "720 × 1280 px", now.AddMinutes(-17), Portrait()),
            Entry.Text("リリース前の確認項目\n・キーボード操作\n・画像の貼り付け\n・複数のモニターを接続した場合の表示位置", now.AddMinutes(-23)),
            Entry.Text("design-notes.md", now.AddMinutes(-50))
        ];
        picker.Present(samples, "");
        Check(picker.Items.SelectedIndex == 0, "Newest selected");
        picker.Move(-1);
        Check(picker.Items.SelectedIndex == 0, "Top boundary");
        picker.Move(20);
        Check(picker.Items.SelectedIndex == samples.Count - 1, "Bottom boundary");
        picker.Move(2 - samples.Count);
        Check(picker.Items.SelectedIndex == 1, "Previous item");
        Check(picker.PreviewImage.Source == samples[1].Thumbnail, "Automatic preview");
        var view = picker.PanelRoot;
        var size = new Size(picker.Width, picker.Height);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        Check(picker.PreviewImage.ActualWidth > 600, "Large preview beside list");
        picker.SetZoom(20, new Point(100, 100));
        Check(picker.ZoomScale.ScaleX == 12 && picker.PanOffset.X > 0, "Cursor zoom and limit");
        picker.Move(1);
        Check(picker.PreviewImage.Source == null && picker.PreviewText.Text == samples[2].Title, "Preview follows selection");
        Check(picker.ZoomScale.ScaleX == 1 && picker.PanOffset.X == 0, "Reset zoom on navigation");
        picker.Move(-1);
        picker.ToggleExpanded();
        view.UpdateLayout();
        Check(picker.ListColumn.Width.Value == 0, "List hidden when expanded");
        picker.ToggleExpanded();
        view.UpdateLayout();
        Check(picker.Items.SelectedIndex == 1 && picker.ListColumn.Width.Value > 0, "Selection preserved");

        if (args is ["--window"])
        {
            picker.ShowActivated = false;
            picker.Opacity = 0;
            picker.Show();
            picker.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            var source = PresentationSource.FromVisual(picker)!;
            void Press(Key key)
            {
                picker.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
                    { RoutedEvent = Keyboard.PreviewKeyDownEvent });
                picker.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            }
            var initial = picker.ActualWidth;
            Press(Key.Space);
            Check(picker.ActualWidth > initial && picker.ImageHost.ActualWidth > initial, "Window expands");
            Press(Key.Add);
            Check(picker.ZoomScale.ScaleX > 1, "Keyboard zoom");
            Press(Key.D0);
            Check(picker.ZoomScale.ScaleX == 1, "Keyboard reset");
            Press(Key.S);
            Check(picker.Items.SelectedIndex == 2, "Navigation while expanded");
            Press(Key.W);
            Press(Key.Escape);
            Check(Math.Abs(picker.ActualWidth - initial) < 2 && picker.Items.SelectedIndex == 1, "Restore original bounds");
            var sample = MarkupChecks.Sample();
            picker.Present([new("画像", "240 × 120 px", now, sample)], "");
            Press(Key.E);
            Check(picker.Editing && picker.Editor.Sheet.Tool == MarkTool.Pen, "Edit starts with pen");
            var sheet = picker.Editor.Sheet;
            var center = sheet.TranslatePoint(new Point(120, 60), picker);
            Check(picker.InputHitTest(center) == sheet && (center - new Point(picker.ActualWidth / 2,
                picker.ActualHeight / 2)).Length < 5, "Scaled drawing surface receives pointer input");
            Press(Key.D2);
            Check(picker.Editor.Sheet.Tool == MarkTool.Arrow, "Switch to arrow");
            Press(Key.D1);
            Check(picker.Editor.Sheet.Tool == MarkTool.Pen, "Switch to pen");
            Press(Key.Escape);
            Check(!picker.Editing && picker.PreviewImage.Source == sample && picker.ListColumn.Width.Value > 0,
                "Esc returns to unchanged image");
            picker.Close();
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

    internal static DrawingImage Portrait()
    {
        var art = new DrawingGroup();
        using (var g = art.Open())
        {
            g.DrawRectangle(new LinearGradientBrush(Colors.Teal, Colors.LightCyan, 90), null, new Rect(0, 0, 72, 128));
            g.DrawEllipse(Brushes.Ivory, null, new Point(24, 35), 12, 12);
            g.DrawGeometry(Brushes.DarkSlateGray, null, Geometry.Parse("M0 110 L52 41 L72 70 V128 H0 Z"));
            g.DrawGeometry(Brushes.MidnightBlue, null, Geometry.Parse("M0 78 L72 114 V128 H0 Z"));
        }
        return new DrawingImage(art);
    }
}
