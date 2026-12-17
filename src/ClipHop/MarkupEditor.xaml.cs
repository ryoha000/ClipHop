using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ClipHop;

public partial class MarkupEditor : UserControl
{
    private static int _color;
    private static int _weight = 1;
    internal event Action? Back;
    internal event Action<bool>? Accept;

    public MarkupEditor()
    {
        InitializeComponent();
        Sheet.Changed += () =>
        {
            Undo.IsEnabled = Sheet.CanUndo;
            Redo.IsEnabled = Sheet.CanRedo;
        };
        foreach (var button in Tools.Children.Cast<RadioButton>())
            button.Checked += (_, _) => Sheet.Tool = (MarkTool)Tools.Children.IndexOf(button);
        foreach (var button in Palette.Children.Cast<RadioButton>())
            button.Checked += (_, _) =>
            {
                _color = Palette.Children.IndexOf(button);
                Sheet.Ink = button.Background;
            };
        foreach (var button in Weights.Children.Cast<RadioButton>())
            button.Checked += (_, _) =>
            {
                _weight = Weights.Children.IndexOf(button);
                Sheet.Weight = _weight switch { 0 => .55, 1 => 1, _ => 1.8 };
            };
        Sheet.Ink = ((RadioButton)Palette.Children[0]).Background;
        ((RadioButton)Palette.Children[_color]).IsChecked = true;
        ((RadioButton)Weights.Children[_weight]).IsChecked = true;
    }

    internal void Start(BitmapSource image)
    {
        Sheet.SetImage(image);
        ((RadioButton)Tools.Children[0]).IsChecked = true;
        Status.Text = $"{image.PixelWidth} × {image.PixelHeight} px　　1 – 4 でツール切替　　Ctrl + Z で元に戻す";
        Focus();
    }

    internal void HandleKey(KeyEventArgs e)
    {
        e.Handled = true;
        if (Sheet.DrawingNow)
        {
            if (e.Key == Key.Escape) Sheet.CancelStroke();
            return;
        }
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.Z) Sheet.Undo();
            if (e.Key == Key.Y) Sheet.Redo();
            if (e.Key is Key.Enter or Key.C && !e.IsRepeat) Accept?.Invoke(true);
        }
        else if (Keyboard.Modifiers == ModifierKeys.None)
        {
            if (e.Key == Key.Escape && !e.IsRepeat) Back?.Invoke();
            if (e.Key == Key.Enter && !e.IsRepeat) Accept?.Invoke(false);
            if (e.Key is >= Key.D1 and <= Key.D4 or >= Key.NumPad1 and <= Key.NumPad4)
            {
                int index = e.Key >= Key.NumPad1 ? e.Key - Key.NumPad1 : e.Key - Key.D1;
                ((RadioButton)Tools.Children[index]).IsChecked = true;
            }
        }
    }

    private void UndoClick(object sender, RoutedEventArgs e) => Sheet.Undo();
    private void RedoClick(object sender, RoutedEventArgs e) => Sheet.Redo();
    private void BackClick(object sender, RoutedEventArgs e) => Back?.Invoke();
    private void CopyClick(object sender, RoutedEventArgs e) => Accept?.Invoke(true);
    private void PasteClick(object sender, RoutedEventArgs e) => Accept?.Invoke(false);
}
