using System.Text.Json;

namespace Translator;

internal sealed class HistoryStore(string? path)
{
    private readonly string? path = string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);

    internal static HistoryStore ForCurrentUser()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        // Do not fall back to the working directory if the user profile is unavailable.
        return new HistoryStore(string.IsNullOrWhiteSpace(local) ? null : Path.Combine(local, "Translator", "history.json"));
    }

    internal List<TranslationHistoryEntry> Load(IReadOnlyCollection<Language> languages)
    {
        if (path is null) throw new IOException("Local history storage is unavailable.");
        List<TranslationHistoryEntry>? entries;
        try
        {
            using var stream = File.OpenRead(path);
            entries = JsonSerializer.Deserialize<List<TranslationHistoryEntry>>(stream);
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }

        // Validate the whole file before accepting any entries, so a damaged file is not overwritten.
        if (entries is null || entries.Any(entry => entry is null ||
            !languages.Contains(entry.Source) || !languages.Contains(entry.Target) ||
            entry.Source == entry.Target || string.IsNullOrWhiteSpace(entry.Original) ||
            entry.Translation is null || entry.TranslatedAt == default))
            throw new InvalidDataException("Invalid translation history.");

        return entries;
    }

    internal void Save(IEnumerable<TranslationHistoryEntry> entries)
    {
        if (path is null) throw new IOException("Local history storage is unavailable.");
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, $"history-{Guid.NewGuid():N}.tmp");
        try
        {
            // Flush a complete document before replacing the previous file on the same volume.
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, entries);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            // If replacement fails, the previous history remains intact.
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
