namespace TinyIcon.Models;

/// <summary>Files dropped on the window, or on one <paramref name="Target"/> inside it when not null.</summary>
public sealed record FileDrop(IReadOnlyList<string> Files, object? Target = null)
{
    /// <summary>The only file that is used, as an icon is a single document; null when there is none.</summary>
    public string? Path => Files.Count > 0 ? Files[0] : null;

    /// <summary>Whether the drop opens an icon, which concerns the whole window whatever the target.</summary>
    public bool IsIcon => IsIconFile(Path);

    public static bool IsIconFile(string? path) =>
        string.Equals(System.IO.Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase);
}
