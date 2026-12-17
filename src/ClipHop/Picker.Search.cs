using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ClipHop;

public partial class Picker
{
    private List<Entry> _all = [];
    private string _empty = "";
    private int _kind;
    private bool _ready;

    internal void RefreshLocal()
    {
        if (Editing) { _refreshAfterEdit = true; return; }
        if (!_ready || _busy || _store == null || !IsVisible) return;
        var updated = _store.Snapshot();
        if (updated.Count == 0) return;
        var current = Items.SelectedIndex > 0 ? Items.SelectedItem as Entry : null;
        _all = updated;
        Placeholder.Text = "履歴を検索";
        Filter(current);
    }

    internal static bool Matches(Entry entry, int kind, string[] words)
    {
        if (kind == 1 && entry.IsImage || kind == 2 && !entry.IsImage || kind == 3 && !entry.IsLink)
            return false;
        foreach (var word in words)
        {
            if (Contains(entry.FullText ?? entry.Title, word) || Contains(entry.Source, word) ||
                Contains(entry.Detail, word) || Contains(entry.Time, word)) continue;
            if (entry.Local?.Ocr is string ocr && (Contains(ocr, word) || Contains(ocr.Replace(" ", ""), word)))
                continue;
            return false;
        }
        return true;
    }

    private static bool Contains(string text, string word) =>
        text.Contains(word, StringComparison.OrdinalIgnoreCase) ||
        (word.Any(c => c > 127) && CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, word,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType) >= 0);

    private void Filter(Entry? keep = null)
    {
        if (!_ready) return;
        var words = Search.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var results = _all.Where(e => Matches(e, _kind, words)).ToList();
        Count.Text = $"{results.Count} 件";
        Message.Text = _all.Count == 0 ? _empty : results.Count == 0 ? "一致する履歴がありません" : "";
        Items.ItemsSource = results;
        if (results.Count == 0)
        {
            if (_expanded) ToggleExpanded();
            PreviewPane.Visibility = Visibility.Collapsed;
            PreviewImage.Source = null;
            PreviewText.Text = "";
            ZoomKeys.Visibility = Visibility.Collapsed;
            return;
        }
        var index = keep == null ? -1 : results.IndexOf(keep);
        Items.SelectedIndex = Math.Max(0, index);
        Items.ScrollIntoView(Items.SelectedItem);
    }

    private void ChangeKind(object sender, RoutedEventArgs e)
    {
        if (Kinds == null) return;
        _kind = Math.Max(0, Kinds.Children.IndexOf((RadioButton)sender));
        Filter();
    }

    private void SearchFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (LetterKeys == null) return;
        bool active = Search.IsKeyboardFocused;
        SearchBorder.BorderBrush = new SolidColorBrush(active ? Color.FromRgb(137, 238, 210) : Color.FromRgb(73, 72, 78));
        LetterKeys.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
        SearchHint.Text = active ? "Tab で一覧" : "Ctrl + F";
        PreviewHint.Text = active ? "空白を入力" : _expanded ? "一覧に戻る" : "拡大表示";
        EscapeHint.Text = active || Search.Text.Length > 0 ? "戻る" : _expanded ? "戻る" : "閉じる";
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        Placeholder.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (EscapeHint != null) EscapeHint.Text = Search.IsKeyboardFocused || _expanded || Search.Text.Length != 0 ? "戻る" : "閉じる";
        Filter();
    }

    private void TypeToSearch(object sender, TextCompositionEventArgs e)
    {
        if (Editing || Search.IsKeyboardFocused || _busy || e.Text.Length == 0 || char.IsControl(e.Text[0])) return;
        e.Handled = true;
        Search.Focus();
        Search.Text += e.Text;
        Search.CaretIndex = Search.Text.Length;
    }

    private void FocusList()
    {
        if (_expanded) PreviewPane.Focus();
        else Items.Focus();
    }

    private bool SearchKey(KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.F)
            {
                Search.Focus();
                Search.SelectAll();
                return true;
            }
            if (e.Key == Key.P)
            {
                ((RadioButton)Kinds.Children[(_kind + 1) % Kinds.Children.Count]).IsChecked = true;
                return true;
            }
            if (e.Key == Key.Delete && !e.IsRepeat && !Search.IsKeyboardFocused &&
                Items.SelectedItem is Entry { Local: { } local } item)
            {
                try
                {
                    var index = Items.SelectedIndex;
                    _store?.Remove(local.Id);
                    _all.Remove(item);
                    _empty = "ClipHop の履歴は空です";
                    Filter();
                    Move(index);
                }
                catch (Exception) { MessageBox.Show(this, "この項目を削除できませんでした。", "ClipHop"); }
                return true;
            }
        }
        if (Keyboard.Modifiers != ModifierKeys.None) return false;
        if (e.Key == Key.Tab)
        {
            if (Search.IsKeyboardFocused) FocusList();
            else Search.Focus();
            return true;
        }
        if (e.Key == Key.Escape && (Search.IsKeyboardFocused || !_expanded && Search.Text.Length > 0))
        {
            Search.Clear();
            FocusList();
            return true;
        }
        if (!Search.IsKeyboardFocused && e.Key == Key.OemQuestion)
        {
            Search.Focus();
            return true;
        }
        return false;
    }
}
