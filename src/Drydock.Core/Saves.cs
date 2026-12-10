namespace Drydock.Core;

/// <param name="Source">The extra folder from settings it was found through, null for the game's own folder.</param>
public sealed record SaveInfo(string Name, string File, DateTime Written, string? Source = null)
{
    public string Dir => Path.GetDirectoryName(File)!;
}

/// <summary>The saves in the game's SaveGames folder and in extra folders.</summary>
public static class Saves
{
    const string SaveFile = "savegame.vrb";

    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpaceEngineers2", "AppData", "SaveGames");

    /// <summary>Saves newest first.</summary>
    public static List<SaveInfo> List(string? root = null) => InFolder(root ?? Root, null);

    /// <summary>The game's saves, then each extra folder's, each newest first. A save reachable twice lists once.</summary>
    public static List<SaveInfo> ListAll(IEnumerable<string> folders, string? root = null)
    {
        var all = List(root);
        var seen = all.Select(s => Path.GetFullPath(s.File)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
            foreach (var save in InFolder(folder, folder))
                if (seen.Add(Path.GetFullPath(save.File)))
                    all.Add(save);
        return all;
    }

    // a folder holding savegame.vrb is one save, otherwise its subfolders are; dot folders are the game's autosaves and backups
    static List<SaveInfo> InFolder(string folder, string? source)
    {
        if (!Directory.Exists(folder))
            return [];
        var dirs = System.IO.File.Exists(Path.Combine(folder, SaveFile))
            ? [folder]
            : Directory.EnumerateDirectories(folder).Where(d => !Path.GetFileName(d).StartsWith('.'));
        return dirs
            .Select(d => Path.Combine(d, SaveFile))
            .Where(System.IO.File.Exists)
            .Select(f => new SaveInfo(Path.GetFileName(Path.GetDirectoryName(f))!, f, System.IO.File.GetLastWriteTime(f), source))
            .OrderByDescending(s => s.Written)
            .ToList();
    }

    /// <summary>A save folder path, a folder name, its number in <see cref="ListAll"/>, or a unique part of its name.</summary>
    public static string Resolve(string query, string? root = null, IEnumerable<string>? folders = null)
    {
        if (Directory.Exists(query) && System.IO.File.Exists(Path.Combine(query, SaveFile)))
            return Path.Combine(query, SaveFile);
        var saves = ListAll(folders ?? [], root);
        var exact = saves.FirstOrDefault(s => s.Name.Equals(query, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
            return exact.File;
        if (int.TryParse(query, out int n) && n >= 1 && n <= saves.Count)
            return saves[n - 1].File;
        var matches = saves.Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 1)
            return matches[0].File;
        var hint = matches.Count == 0
            ? "Run 'saves' to see them."
            : "It matches: " + string.Join(", ", matches.Take(8).Select(s => $"\"{s.Name}\""));
        throw new FileNotFoundException($"No single save matches '{query}'. {hint}");
    }

    /// <summary>Copies a save folder into the game's folder under a free name and returns the new folder. Never overwrites.</summary>
    public static string CopyInto(string saveDir, string? root = null)
    {
        root ??= Root;
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(saveDir)));
        var target = Path.Combine(root, name);
        for (int n = 2; Directory.Exists(target); n++)
            target = Path.Combine(root, $"{name} ({n})");
        CopyTree(saveDir, target);
        return target;
    }

    static void CopyTree(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
            System.IO.File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (var dir in Directory.EnumerateDirectories(from).Where(d => Path.GetFileName(d) is not (".autosaves" or ".backups")))
            CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)));
    }
}
