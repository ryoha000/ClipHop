using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipHop;

internal record StoredClip(Guid Id, DateTimeOffset Time, string Source, string Digest,
    string? Text, byte[]? Thumbnail, int Width, int Height, string Ocr)
{
    public bool Image => Thumbnail != null;

    public Entry Entry()
    {
        var entry = Image
            ? new Entry("画像", $"{Width} × {Height} px", Time, ClipStore.Decode(Thumbnail!))
            : ClipHop.Entry.Text(Text!, Time);
        return entry with { Local = this };
    }
}

// Files have a random name and two independently protected sections. Only the index
// (text, OCR, source and tiny preview) stays in memory between picker invocations.
internal sealed class ClipStore(string folder)
{
    internal const int Limit = 500;
    private const long ByteLimit = 512L * 1024 * 1024;
    private const int CharacterLimit = 16 * 1024 * 1024;
    private readonly List<(Entry Entry, long Size)> _entries = [];
    private readonly object _gate = new();

    private string PathFor(Guid id) => Path.Combine(folder, $"{id:N}.clip");
    private static byte[] Protect(byte[] bytes, Guid id) =>
        ProtectedData.Protect(bytes, id.ToByteArray(), DataProtectionScope.CurrentUser);
    private static byte[] Unprotect(byte[] bytes, Guid id) =>
        ProtectedData.Unprotect(bytes, id.ToByteArray(), DataProtectionScope.CurrentUser);

    public void Load()
    {
        Directory.CreateDirectory(folder);
        lock (_gate)
        {
            _entries.Clear();
            foreach (var path in Directory.EnumerateFiles(folder, "*.clip"))
            {
                if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out var id)) continue;
                try
                {
                    using var input = File.OpenRead(path);
                    using var reader = new BinaryReader(input);
                    var length = reader.ReadInt32();
                    if (length is <= 0 or > 16000000 || length > input.Length - 4) continue;
                    var record = JsonSerializer.Deserialize<StoredClip>(Unprotect(reader.ReadBytes(length), id));
                    if (record == null || record.Id != id || (record.Text == null && !record.Image)) continue;
                    _entries.Add((record.Entry(), input.Length));
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    // An unreadable item must not make the rest of the library unavailable.
                }
            }
            foreach (var path in Directory.EnumerateFiles(folder, "*.partial"))
                if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _)) File.Delete(path);
            Prune();
        }
    }

    public List<Entry> Snapshot()
    {
        lock (_gate) return _entries.Select(x => x.Entry).ToList();
    }

    public void Save(string? text, byte[]? png, DateTimeOffset time, string source, string ocr = "")
    {
        if (png == null && string.IsNullOrEmpty(text)) return;
        var id = Guid.NewGuid();
        var digest = Convert.ToHexString(SHA256.HashData(png ?? Encoding.UTF8.GetBytes(text!)));
        var image = png == null ? null : Decode(png);
        var record = new StoredClip(id, time, source, digest, text,
            image == null ? null : Encode(Resize(image, 144)), image?.PixelWidth ?? 0,
            image?.PixelHeight ?? 0, ocr);
        var entry = record.Entry();
        var header = Protect(JsonSerializer.SerializeToUtf8Bytes(record), id);
        var path = PathFor(id);
        var temp = Path.ChangeExtension(path, ".partial");
        try
        {
            long bytes;
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(output))
            {
                writer.Write(header.Length);
                writer.Write(header);
                if (png != null) writer.Write(Protect(png, id));
                bytes = output.Length;
                output.Flush(true);
            }
            lock (_gate)
            {
                File.Move(temp, path);
                _entries.Add((entry, bytes));
                Prune();
            }
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void Prune()
    {
        lock (_gate)
        {
            _entries.Sort((a, b) => b.Entry.Timestamp.CompareTo(a.Entry.Timestamp));
            var oldest = DateTimeOffset.UtcNow.AddDays(-30);
            HashSet<string> seen = [];
            long bytes = 0;
            int count = 0, chars = 0;
            foreach (var (entry, size) in _entries.ToArray())
            {
                var clip = entry.Local!;
                if (seen.Add(clip.Digest) && clip.Time >= oldest && ++count <= Limit &&
                    (bytes += size) <= ByteLimit && (chars += clip.Text?.Length ?? 0) <= CharacterLimit)
                    continue;
                Remove(clip.Id);
            }
        }
    }

    public void Remove(Guid id)
    {
        lock (_gate)
        {
            File.Delete(PathFor(id));
            _entries.RemoveAll(x => x.Entry.Local?.Id == id);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.clip"))
                if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out var id)) Remove(id);
            _entries.Clear();
        }
    }

    public byte[] ReadImage(Guid id)
    {
        using var input = File.OpenRead(PathFor(id));
        using var reader = new BinaryReader(input);
        var length = reader.ReadInt32();
        if (length <= 0 || length >= input.Length - 4 || input.Length > 64L * 1024 * 1024)
            throw new InvalidDataException();
        input.Position = 4L + length;
        return Unprotect(reader.ReadBytes((int)(input.Length - input.Position)), id);
    }

    internal static BitmapSource Decode(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var result = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        result.Freeze();
        return result;
    }

    internal static BitmapSource Resize(BitmapSource image, int max)
    {
        var ratio = (double)max / Math.Max(image.PixelWidth, image.PixelHeight);
        if (ratio >= 1) return image;
        var scaled = new TransformedBitmap(image, new ScaleTransform(ratio, ratio));
        scaled.Freeze();
        return scaled;
    }

    internal static byte[] Encode(BitmapSource image)
    {
        using var output = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        // BitmapFrame.Create(image) also reads metadata from the original
        // decoder. That decoder belongs to the clipboard STA even after Freeze().
        encoder.Frames.Add(BitmapFrame.Create(image, null, null, null));
        encoder.Save(output);
        return output.ToArray();
    }
}
