using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Clipboard = Windows.ApplicationModel.DataTransfer.Clipboard;
using BitmapDecoder = Windows.Graphics.Imaging.BitmapDecoder;

namespace ClipHop;

internal record Entry(string Title, string Detail, DateTimeOffset Timestamp,
    ImageSource? Thumbnail = null, ClipboardHistoryItem? Item = null)
{
    public string? FullText { get; init; }
    public StoredClip? Local { get; init; }
    public string Source => Local?.Source ?? (Item != null ? "Win + V" : "");
    public bool IsImage => Thumbnail != null || Local?.Image == true;
    public bool IsLink => FullText is { Length: < 4096 } text &&
        Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http";

    public string Time => Timestamp.LocalDateTime.ToString(
        Timestamp.LocalDateTime.Date == DateTime.Today ? "HH:mm:ss" : "M/d  HH:mm:ss",
        CultureInfo.InvariantCulture);

    public string Label => $"{Title}　{Detail}　{Time}";

    public static Entry Text(string text, DateTimeOffset time)
    {
        // Bound formatting work even for multi-megabyte copies. The original is never truncated.
        var prefix = text[..Math.Min(text.Length, 400)];
        var title = string.Join(" ", prefix.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (title.Length == 0) title = "（空白・改行）";
        if (text.Length > prefix.Length) title += "…";
        return new(title, $"テキスト  ·  {text.Length:N0} 文字", time) { FullText = text };
    }
}

internal static class History
{
    internal static Task<(List<Entry> Entries, string Message)> ResolveAsync(List<Entry> local,
        bool fallback, Func<Task<(List<Entry>, string)>> windows)
    {
        if (local.Count != 0) return Task.FromResult((local, ""));
        return fallback ? windows() : Task.FromResult((local, "ClipHop の履歴は空です"));
    }

    public static async Task<(List<Entry> Entries, string Message)> ReadAsync()
    {
        var result = await Clipboard.GetHistoryItemsAsync();
        if (result.Status == ClipboardHistoryItemsResultStatus.ClipboardHistoryDisabled)
            return ([], "Win + V でクリップボードの履歴をオンにしてください");
        if (result.Status != ClipboardHistoryItemsResultStatus.Success)
            return ([], "Windows が履歴へのアクセスを許可していません");

        var entries = new List<Entry>();
        foreach (var item in result.Items.OrderByDescending(i => i.Timestamp))
        {
            try
            {
                var data = item.Content;
                Entry entry;
                if (data.Contains(StandardDataFormats.Bitmap))
                {
                    try
                    {
                        entry = await ImageAsync(item, 144);
                    }
                    catch (Exception)
                    {
                        entry = new("画像", "プレビューなし", item.Timestamp);
                    }
                }
                else if (data.Contains(StandardDataFormats.Text))
                    entry = Entry.Text(await data.GetTextAsync(), item.Timestamp);
                else if (data.Contains(StandardDataFormats.Html))
                    entry = new("HTML", "書式付きテキスト", item.Timestamp);
                else continue;

                entries.Add(entry with { Item = item });
            }
            catch (Exception)
            {
                // Windows can remove individual entries while their data is being read.
            }
        }
        return (entries, entries.Count != 0 ? "" : result.Items.Count > 0
            ? "表示できるテキストや画像がありません" : "テキストや画像をコピーすると、ここに表示されます");
    }

    public static async Task<Entry> ImageAsync(ClipboardHistoryItem item, int? maxPixels)
    {
        var data = item.Content;
        using var stream = await (await data.GetBitmapAsync()).OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(stream);
        double scale = 1;
        if (maxPixels is int limit)
        {
            scale = Math.Min(1.0, (double)limit / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
            scale = Math.Min(scale, Math.Sqrt(10_000_000d / decoder.PixelWidth / decoder.PixelHeight));
        }
        else if ((ulong)decoder.PixelWidth * decoder.PixelHeight > 25_000_000)
            throw new NotSupportedException("画像が大きすぎます");
        var transform = new BitmapTransform
        {
            ScaledWidth = Math.Max(1, (uint)(decoder.PixelWidth * scale)),
            ScaledHeight = Math.Max(1, (uint)(decoder.PixelHeight * scale))
        };
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyToBuffer(pixels.AsBuffer());
        var thumb = BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, 96, 96,
            PixelFormats.Pbgra32, null, pixels, bitmap.PixelWidth * 4);
        thumb.Freeze();
        return new("画像", $"{decoder.PixelWidth} × {decoder.PixelHeight} px", item.Timestamp, thumb, item);
    }

    public static bool Select(Entry entry)
    {
        try
        {
            return entry.Item != null && Clipboard.SetHistoryItemAsContent(entry.Item)
                == SetHistoryItemAsContentStatus.Success;
        }
        catch (Exception) { return false; }
    }
}
