namespace GimboAudioman.App.Controls;

/// <summary>Liste, die viele Zeilen in einem Schritt markiert: einzeln dauerte das bei 3000 Titeln Sekunden.</summary>
public sealed class TrackList : Wpf.Ui.Controls.ListView
{
    public void Mark(System.Collections.IEnumerable rows) => SetSelectedItems(rows);
}
