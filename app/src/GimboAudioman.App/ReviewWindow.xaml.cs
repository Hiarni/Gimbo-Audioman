using System.Windows;
using System.Windows.Data;
using GimboAudioman.App.ViewModels;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App;

/// <summary>
/// Vorschau vor dem Schreiben: je Datei jedes Feld bisher → neu (auch Cover), einzeln abwählbar.
/// Ergebnis: was geschrieben werden soll, oder null bei Abbrechen.
/// </summary>
public partial class ReviewWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly List<ReviewItem> _items;
    private readonly string _okText;

    public List<Accepted>? Result { get; private set; }

    public ReviewWindow(string heading, string detail, List<ReviewItem> items, string okText, string? note = null)
    {
        InitializeComponent();
        DialogSize.Remember(this, "Review", 1280, 860);
        _items = items;
        _okText = okText;
        Heading.Text = heading;
        Detail.Text = detail;
        if (note is { Length: > 0 })
        {
            Note.Text = note;
            Note.Visibility = Visibility.Visible;
        }
        // Ein einziges neues Cover für alles (ein Album): groß oben zeigen
        var covers = items.Where(i => i.Image is not null).Select(i => i.Image).Distinct().ToList();
        if (covers.Count == 1)
        {
            CoverBrush.ImageSource = covers[0];
            CoverBox.Visibility = Visibility.Visible;
        }
        var view = new ListCollectionView(items);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ReviewItem.Group)));
        List.ItemsSource = view;
        Update();
    }

    /// <summary>Zeigt das Fenster über dem Hauptfenster; null = abgebrochen oder nichts zu tun.</summary>
    public static List<Accepted>? Show(string heading, string detail, IEnumerable<Proposal> proposals, string okText, string? note = null)
    {
        var items = ReviewItem.From(proposals);
        if (items.Count == 0) return [];
        var w = new ReviewWindow(heading, detail, items, okText, note) { Owner = Application.Current.MainWindow is { IsVisible: true } m ? m : null };
        return w.ShowDialog() == true ? w.Result : null;
    }

    private void Update()
    {
        int on = _items.Count(i => i.IsChecked), files = _items.Where(i => i.IsChecked).Select(i => i.Proposal).Distinct().Count();
        int allFiles = _items.Select(i => i.Proposal).Distinct().Count();
        AllBox.IsChecked = on == 0 ? false : on == _items.Count ? true : null;
        Count.Text = L.T($"{on} von {_items.Count} Änderungen gewählt · {files} von {allFiles} Dateien", $"{on} of {_items.Count} changes selected · {files} of {allFiles} files");
        OkButton.Content = $"{_okText} ({on})";
        OkButton.IsEnabled = on > 0;
    }

    private void OnAll(object sender, RoutedEventArgs e)
    {
        var value = _items.Any(i => !i.IsChecked);
        foreach (var i in _items) i.IsChecked = value;
        Update();
    }

    private void OnItem(object sender, RoutedEventArgs e) => Update();

    private void OnOk(object sender, RoutedEventArgs e)
    {
        Result = ReviewItem.Collect(_items);
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
