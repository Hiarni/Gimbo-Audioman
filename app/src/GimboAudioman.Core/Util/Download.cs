namespace GimboAudioman.Core.Util;

/// <summary>Große Datei laden, mit Fortschritt (0 bis 0,9). Kommt eine Minute lang nichts, bricht es ab statt ewig zu warten.</summary>
public static class Download
{
    /// <param name="silence">Längste Pause ohne Daten; nur Tests nehmen eine kürzere.</param>
    public static async Task ToFileAsync(HttpClient http, Uri url, string file, IProgress<double>? progress, CancellationToken ct, TimeSpan? silence = null)
    {
        var limit = silence ?? TimeSpan.FromSeconds(60);
        // HttpClient.Timeout gilt mit ResponseHeadersRead nur bis zu den Kopfzeilen
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(ct);
        quiet.CancelAfter(limit);
        try
        {
            using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, quiet.Token).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            var total = resp.Content.Headers.ContentLength ?? 0;
            await using var src = await resp.Content.ReadAsStreamAsync(quiet.Token).ConfigureAwait(false);
            await using var dst = File.Create(file);
            var buf = new byte[81920];
            long got = 0;
            int n;
            while ((n = await src.ReadAsync(buf, quiet.Token).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                got += n;
                if (total > 0) progress?.Report(0.9 * got / total);
                quiet.CancelAfter(limit);
            }
        }
        catch (OperationCanceledException) when (quiet.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new IOException(L.T("Die Verbindung liefert nichts mehr. Bitte später noch einmal versuchen.", "The connection stopped sending data. Please try again later."));
        }
    }
}
