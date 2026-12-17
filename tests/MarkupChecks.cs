using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipHop;

internal static class MarkupChecks
{
    internal static BitmapSource Sample()
    {
        var image = BitmapSource.Create(240, 120, 144, 144, PixelFormats.Bgra32, null, new byte[240 * 120 * 4], 240 * 4);
        image.Freeze();
        return image;
    }

    private static byte Alpha(BitmapSource image, int x, int y)
    {
        var pixel = new byte[4];
        image.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel[3];
    }

    internal static void Run()
    {
        var source = Sample();
        var canvas = new MarkupCanvas { Weight = 6 };
        canvas.SetImage(source);
        canvas.Begin(new Point(15, 40));
        canvas.Update(new Point(30, 40));
        canvas.Finish(new Point(50, 40));
        var edited = canvas.RenderImage();
        if (edited.PixelWidth != 240 || edited.PixelHeight != 120 || Alpha(edited, 30, 40) != 255 ||
            Alpha(source, 30, 40) != 0 || Alpha(edited, 10, 10) != 0)
            throw new Exception("Pen coverage, original pixels, DPI or alpha");
        canvas.Undo();
        if (canvas.CanUndo || !canvas.CanRedo || Alpha(canvas.RenderImage(), 30, 40) != 0)
            throw new Exception("Undo");
        canvas.Redo();
        var result = canvas.RenderImage();
        var data = ClipboardMonitor.PrepareImage(result, ClipStore.Encode(result));
        var png = (MemoryStream)data.GetData("PNG", false)!;
        if (data.GetImage()?.PixelWidth != 240 || Alpha(ClipStore.Decode(png.ToArray()), 30, 40) == 0)
            throw new Exception("Clipboard bitmap and PNG after redo");
        canvas.Undo();
        foreach (var tool in new[] { MarkTool.Arrow, MarkTool.Rectangle, MarkTool.Ellipse })
        {
            canvas.Tool = tool;
            canvas.Begin(new Point(160, 90));
            canvas.Finish(new Point(40, 30));
            if (canvas.CanRedo || Alpha(canvas.RenderImage(), 100, tool == MarkTool.Arrow ? 60 : 30) == 0)
                throw new Exception($"Reversed drag with {tool}");
            canvas.Undo();
        }
        canvas.Begin(new Point(60, 40));
        canvas.Update(new Point(125, 85));
        canvas.CancelStroke();
        if (canvas.DrawingNow || canvas.CanUndo) throw new Exception("Cancelled stroke");
    }
}
