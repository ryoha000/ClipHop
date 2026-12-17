using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipHop;

internal enum MarkTool { Pen, Arrow, Rectangle, Ellipse }

// A Viewbox handles display scaling. Drawing, hit testing and export all use
// the original bitmap's pixel space, independent of image and monitor DPI.
internal sealed class MarkupCanvas : FrameworkElement
{
    private BitmapSource? _image;
    private readonly Stack<Drawing> _redo = new();
    private readonly List<Drawing> _marks = [];
    private Point? _start;
    private Point _last;
    private readonly PointCollection _curve = new();
    private Drawing? _draft;
    internal MarkTool Tool { get; set; }
    internal Brush Ink { get; set; } = Brushes.Red;
    internal double Weight { get; set; } = 1;
    internal bool CanUndo => _marks.Count != 0;
    internal bool CanRedo => _redo.Count != 0;
    internal bool DrawingNow => _start != null;
    internal event Action? Changed;

    internal void SetImage(BitmapSource? image)
    {
        CancelStroke();
        _image = image;
        Width = image?.PixelWidth ?? 0;
        Height = image?.PixelHeight ?? 0;
        _marks.Clear();
        _redo.Clear();
        Notify();
    }

    private void Notify()
    {
        InvalidateVisual();
        Changed?.Invoke();
    }

    internal void Undo()
    {
        if (DrawingNow || !CanUndo) return;
        _redo.Push(_marks[^1]);
        _marks.RemoveAt(_marks.Count - 1);
        Notify();
    }

    internal void Redo()
    {
        if (DrawingNow || !_redo.TryPop(out var mark)) return;
        _marks.Add(mark);
        Notify();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (_image != null && CaptureMouse()) Begin(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured && DrawingNow) Update(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (IsMouseCaptured && DrawingNow) Finish(e.GetPosition(this));
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) => CancelStroke();

    internal void CancelStroke()
    {
        _draft = null;
        _start = null;
        _curve.Clear();
        if (IsMouseCaptured) ReleaseMouseCapture();
        InvalidateVisual();
    }

    internal void Begin(Point start)
    {
        _curve.Clear();
        _start = _last = start;
        Update(start);
    }

    internal void Finish(Point end)
    {
        Update(end);
        if (_draft != null)
        {
            _draft.Freeze();
            _marks.Add(_draft);
            _redo.Clear();
        }
        _start = null;
        _curve.Clear();
        _draft = null;
        Notify();
    }

    internal void Update(Point cursor)
    {
        if (_start is not Point start) return;
        var end = new Point(Math.Clamp(cursor.X, 0, Width), Math.Clamp(cursor.Y, 0, Height));
        var size = Math.Max(1, Math.Max(Width, Height) / 250) * Weight;
        var pen = new Pen(Ink, size)
        {
            StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round
        };
        var box = new Rect(start, end);
        var delta = end - start;
        var mark = new DrawingGroup();
        using (var dc = mark.Open())
        {
            switch (Tool)
            {
                case MarkTool.Arrow when delta.Length > 0:
                    var head = Math.Min(size * 4.8, delta.Length * .48);
                    var back = delta / delta.Length * head;
                    var side = new Vector(-back.Y, back.X) * .46;
                    dc.DrawLine(pen, start, end - back * .75);
                    var triangle = new StreamGeometry();
                    using (var path = triangle.Open())
                    {
                        path.BeginFigure(end, true, true);
                        path.LineTo(end - back + side, true, false);
                        path.LineTo(end - back - side, true, false);
                    }
                    dc.DrawGeometry(Ink, null, triangle);
                    break;
                case MarkTool.Rectangle when box.Width > 0 && box.Height > 0:
                    dc.DrawRectangle(null, pen, box);
                    break;
                case MarkTool.Ellipse when box.Width > 0 && box.Height > 0:
                    dc.DrawEllipse(null, pen, start + delta * .5, box.Width / 2, box.Height / 2);
                    break;
                case MarkTool.Pen:
                    // Join adjacent midpoints through each sample, keeping the tip at the cursor.
                    if ((_last - end).Length > .25)
                    {
                        _curve.Add(_last);
                        _curve.Add(_last + (end - _last) * .5);
                        _last = end;
                    }
                    if (_curve.Count == 0) dc.DrawEllipse(Ink, null, start, size / 2, size / 2);
                    else
                    {
                        var line = new StreamGeometry();
                        using (var path = line.Open())
                        {
                            path.BeginFigure(start, false, false);
                            path.PolyQuadraticBezierTo(_curve, true, true);
                            path.LineTo(_last, true, true);
                        }
                        dc.DrawGeometry(null, pen, line);
                    }
                    break;
            }
        }
        _draft = mark.Children.Count > 0 ? mark : null;
        InvalidateVisual();
    }

    private void Draw(DrawingContext dc)
    {
        if (_image == null) return;
        dc.DrawImage(_image, new Rect(0, 0, Width, Height));
        foreach (var mark in _marks) dc.DrawDrawing(mark);
    }

    protected override void OnRender(DrawingContext dc)
    {
        Draw(dc);
        if (_draft != null) dc.DrawDrawing(_draft);
    }

    internal BitmapSource RenderImage()
    {
        if (_image == null || DrawingNow) throw new InvalidOperationException();
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) Draw(dc);
        var result = new RenderTargetBitmap(_image.PixelWidth, _image.PixelHeight, 96, 96, PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
    }
}
