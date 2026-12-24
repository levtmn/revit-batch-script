namespace RevitBatch.Core;

/// <summary>
/// One typed or drag-and-dropped line is one path (ТЗ v1.5 section 5.3, decisions 45–46).
/// Windows quotes dropped paths that contain spaces; users may delete one of those quotes.
/// Inner spaces never split the path, and the line is never parsed like a command line.
/// </summary>
public static class PathInput
{
    public const string MultiplePathsMessage = "Укажите один путь: строка содержит несколько путей или лишние кавычки.";

    /// <summary>
    /// Returns the normalized path, "" for an empty line, or null with <paramref name="error"/> set
    /// when a quote remains inside the line (for example, several files were dropped at once).
    /// </summary>
    public static string? Normalize(string raw, out string? error)
    {
        error = null;
        // Outer whitespace, then any leading/trailing quotes (paired or not), then whitespace again.
        var path = raw.Trim().Trim('"').Trim();
        if (path.Contains('"')) { error = MultiplePathsMessage; return null; }
        return path;
    }
}
