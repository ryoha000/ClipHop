using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace ClipHop;

internal sealed class ClipboardMonitor : IDisposable
{
    private const string OwnFormat = "ClipHop.Restored";
    private const string Exclusion = "ExcludeClipboardContentFromMonitorProcessing";
    private readonly HwndSource _window;
    private readonly ClipStore _store;
    private readonly Action<string> _error;
    private bool _paused;
    private int _generation;
    private uint _last;
    private Task _pending = Task.CompletedTask;
    private readonly SemaphoreSlim _images = new(1);
    private int _queuedImages;
    public event Action? Saved;
    public Task Pending => _pending;

    public ClipboardMonitor(ClipStore store, bool paused, Action<string> error, bool listen = true)
    {
        _store = store;
        _error = error;
        _paused = paused;
        _window = new HwndSource(new HwndSourceParameters("ClipHop clipboard listener")
        {
            ParentWindow = -3, WindowStyle = 0, Width = 0, Height = 0
        });
        _window.AddHook(Receive);
        if (listen && !AddClipboardFormatListener(_window.Handle))
            throw new InvalidOperationException("クリップボードを監視できません。");
    }

    public void Dispose()
    {
        RemoveClipboardFormatListener(_window.Handle);
        _window.Dispose();
    }

    public void Pause(bool paused)
    {
        _paused = paused;
        _generation++;
    }

    public async Task ClearAsync()
    {
        ++_generation;
        await _pending;
        _store.Clear();
    }

    private nint Receive(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message == 0x031D && !_paused) // WM_CLIPBOARDUPDATE
        {
            var sequence = GetClipboardSequenceNumber();
            if (sequence != _last)
            {
                _last = sequence;
                var generation = _generation;
                var now = DateTimeOffset.Now;
                // Enter a Dispatcher operation explicitly so delayed clipboard reads
                // resume on the STA even when the native message has no .NET context.
                _window.Dispatcher.InvokeAsync(() => ReadChange(sequence, generation, now));
            }
        }
        return 0;
    }

    private async void ReadChange(uint sequence, int generation, DateTimeOffset time)
    {
        for (int retry = 0; retry < 6; ++retry)
        {
            await Task.Delay(retry == 0 ? 8 : 30);
            if (_paused || generation != _generation || sequence != GetClipboardSequenceNumber()) return;
            try
            {
                var app = Owner();
                if (IsPrivate(app) || !AllowsHistory()) return;
                var data = Clipboard.GetDataObject();
                if (data != null) Capture(data, app, time, sequence);
                return;
            }
            catch (COMException) { }
            catch (Exception) { return; }
        }
    }

    internal void Capture(IDataObject data, string app, DateTimeOffset time, uint? sequence = null)
    {
        if (_paused || IsPrivate(app) || data.GetDataPresent(OwnFormat, false) ||
            data.GetDataPresent(Exclusion, false) || data.GetDataPresent("Clipboard Viewer Ignore", false)) return;
        BitmapSource? image = null;
        string? text = null;
        if (data.GetDataPresent("PNG", false) && data.GetData("PNG", false) is MemoryStream png)
        {
            if (png.Length > 32 * 1024 * 1024) return;
            try { image = ClipStore.Decode(png.ToArray()); }
            catch (Exception) { /* Try the standard bitmap representation. */ }
        }
        if (image == null && data.GetDataPresent(DataFormats.Bitmap))
            image = data.GetData(DataFormats.Bitmap) as BitmapSource;
        if (sequence.HasValue && image == null && Clipboard.ContainsImage()) image = Clipboard.GetImage();
        if (image != null)
        {
            if ((long)image.PixelWidth * image.PixelHeight > 25_000_000 || _queuedImages >= 4) return;
            image.Freeze();
        }
        else if (data.GetDataPresent(DataFormats.UnicodeText))
        {
            text = data.GetData(DataFormats.UnicodeText) as string;
            if (string.IsNullOrEmpty(text) || text.Length > 1_000_000) return;
        }
        else return;
        if (_paused || sequence.HasValue && sequence.Value != GetClipboardSequenceNumber()) return;
        var save = SaveAsync(text, image, time, app, _generation);
        _pending = _pending.IsCompleted ? save : Task.WhenAll(_pending, save);
    }

    private async Task SaveAsync(string? text, BitmapSource? image, DateTimeOffset time, string app, int generation)
    {
        if (image != null)
        {
            _queuedImages++;
            await _images.WaitAsync();
        }
        try
        {
            if (generation != _generation) return;
            await Task.Run(async () =>
            {
                byte[]? png = image == null ? null : ClipStore.Encode(image);
                if (png?.Length > 32 * 1024 * 1024) return;
                var ocr = image == null ? "" : await RecognizeAsync(image);
                if (generation == Volatile.Read(ref _generation)) _store.Save(text, png, time, app, ocr);
            });
            if (generation == _generation) Saved?.Invoke();
        }
        catch (Exception) { _error("履歴を保存できませんでした。空き容量と保存先を確認してください。"); }
        finally
        {
            if (image != null) { --_queuedImages; _images.Release(); }
        }
    }

    internal static async Task<string> RecognizeAsync(BitmapSource image)
    {
        try
        {
            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine == null) return "";
            var small = ClipStore.Resize(image, Math.Min(2048, (int)OcrEngine.MaxImageDimension));
            var bgra = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
            var pixels = new byte[bgra.PixelWidth * bgra.PixelHeight * 4];
            bgra.CopyPixels(pixels, bgra.PixelWidth * 4, 0);
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(), BitmapPixelFormat.Bgra8,
                bgra.PixelWidth, bgra.PixelHeight, BitmapAlphaMode.Ignore);
            var result = await engine.RecognizeAsync(bitmap).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            return result.Text;
        }
        catch (Exception) { return ""; } // OCR language packs are optional.
    }

    private static string Owner()
    {
        var hwnd = GetClipboardOwner();
        if (hwnd == 0) return "";
        GetWindowThreadProcessId(hwnd, out var id);
        using var process = Process.GetProcessById((int)id);
        return process.ProcessName;
    }

    internal static bool IsPrivate(string app) => app.ToLowerInvariant() is
        "1password" or "1password-bin" or "keepass" or "keepassxc" or "bitwarden" or "dashlane"
        or "protonpass" or "nordpass" or "enpass" or "keeper" or "cliphop";

    private static bool AllowsHistory()
    {
        if (IsClipboardFormatAvailable(RegisterClipboardFormat(Exclusion))) return false;
        var optIn = RegisterClipboardFormat("CanIncludeInClipboardHistory");
        if (!IsClipboardFormatAvailable(optIn)) return true;
        if (!OpenClipboard(0)) throw new COMException();
        try
        {
            var handle = GetClipboardData(optIn);
            if (handle == 0 || GlobalSize(handle) < 4) return false;
            var p = GlobalLock(handle);
            if (p == 0) return false;
            try { return Marshal.ReadInt32(p) == 1; }
            finally { GlobalUnlock(handle); }
        }
        finally { CloseClipboard(); }
    }

    private static DataObject NewOutput()
    {
        var data = new DataObject();
        data.SetData(OwnFormat, new MemoryStream([1]), false);
        data.SetData("CanUploadToCloudClipboard", new MemoryStream(new byte[4]), false);
        return data;
    }

    internal static DataObject PrepareImage(BitmapSource image, byte[] png)
    {
        var data = NewOutput();
        data.SetImage(image);
        data.SetData("PNG", new MemoryStream(png), false);
        return data;
    }

    internal static DataObject Prepare(StoredClip clip, byte[]? png)
    {
        if (png != null) return PrepareImage(ClipStore.Decode(png), png);
        var data = NewOutput();
        data.SetText(clip.Text ?? throw new InvalidDataException());
        return data;
    }

    internal static bool Restore(StoredClip clip, byte[]? png)
    {
        try
        {
            Clipboard.SetDataObject(Prepare(clip, png), true);
            return true;
        }
        catch (Exception) { return false; }
    }

    [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(nint hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(nint hwnd);
    [DllImport("user32.dll")] private static extern nint GetClipboardOwner();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll")] private static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")] private static extern bool OpenClipboard(nint owner);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern nint GetClipboardData(uint format);
    [DllImport("kernel32.dll")] private static extern nint GlobalLock(nint handle);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(nint handle);
    [DllImport("kernel32.dll")] private static extern nuint GlobalSize(nint handle);
}
