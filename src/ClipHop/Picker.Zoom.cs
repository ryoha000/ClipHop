using System.Windows;
using System.Windows.Input;

namespace ClipHop;

public partial class Picker
{
    private Point? _dragStart;
    private Vector _dragOffset;
    private bool _moved;

    private void ResetZoom()
    {
        if (ImageHost.IsMouseCaptured) ImageHost.ReleaseMouseCapture();
        ZoomScale.ScaleX = ZoomScale.ScaleY = 1;
        PanOffset.X = PanOffset.Y = 0;
        ZoomInfo.Text = "";
        ImageHost.Cursor = Cursors.Hand;
    }

    internal void SetZoom(double factor, Point? pointer = null)
    {
        if (PreviewImage.Source == null) return;
        var zoom = Math.Clamp(factor, 1, 12);
        if (zoom < 1.001) { ResetZoom(); return; }

        // Keep the point under the cursor stationary as the scale changes.
        var center = new Point(ImageHost.ActualWidth / 2, ImageHost.ActualHeight / 2);
        var anchor = (pointer ?? center) - center;
        var ratio = zoom / ZoomScale.ScaleX;
        ZoomScale.ScaleX = ZoomScale.ScaleY = zoom;
        ClampPan(anchor.X + (PanOffset.X - anchor.X) * ratio,
                 anchor.Y + (PanOffset.Y - anchor.Y) * ratio);
        ZoomInfo.Text = $"{zoom:0.##}×";
        ImageHost.Cursor = Cursors.SizeAll;
    }

    private void ClampPan(double x, double y)
    {
        if (PreviewImage.Source is not { } image) return;
        var width = ImageHost.ActualWidth;
        var height = ImageHost.ActualHeight;
        var scale = Math.Min(width / image.Width, height / image.Height) * ZoomScale.ScaleX;
        var dx = Math.Max(0, (image.Width * scale - width) / 2);
        var dy = Math.Max(0, (image.Height * scale - height) / 2);
        PanOffset.X = Math.Clamp(x, -dx, dx);
        PanOffset.Y = Math.Clamp(y, -dy, dy);
    }

    private void OnImageResize(object sender, SizeChangedEventArgs e)
    {
        ClampPan(PanOffset.X, PanOffset.Y);
        ZoomKeys.Visibility = Width >= 850 && PreviewImage.Source != null
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        SetZoom(ZoomScale.ScaleX * Math.Pow(1.2, e.Delta / 120.0), e.GetPosition(ImageHost));
        e.Handled = true;
    }

    private void StartPan(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(ImageHost);
        _dragOffset = new Vector(PanOffset.X, PanOffset.Y);
        _moved = false;
        ImageHost.CaptureMouse();
        e.Handled = true;
    }

    private void StopPan(object sender, MouseEventArgs e) => _dragStart = null;

    private void Pan(object sender, MouseEventArgs e)
    {
        if (_dragStart is not Point start) return;
        var delta = e.GetPosition(ImageHost) - start;
        if (!_moved && delta.Length < 4) return;
        _moved = true;
        ClampPan(_dragOffset.X + delta.X, _dragOffset.Y + delta.Y);
    }

    private void EndPan(object sender, MouseButtonEventArgs e)
    {
        var click = _dragStart != null && !_moved;
        ImageHost.ReleaseMouseCapture();
        if (click) ToggleExpanded();
        e.Handled = true;
    }
}
