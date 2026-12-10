using System.Diagnostics;
using System.Text.Json;

namespace Drydock.Core;

/// <summary>The installed game's version and the version that wrote a save.</summary>
public static class GameVersions
{
    /// <summary>The game version in the save folder's .container-info, null when missing or unreadable.</summary>
    public static string? Save(string saveDir)
    {
        try
        {
            var path = Path.Combine(saveDir, ".container-info");
            if (!File.Exists(path))
                return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.TryGetProperty("$Bundles", out var bundles) && bundles.TryGetProperty("Game2", out var game)
                ? game.GetString()
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The file version of SpaceEngineers2.exe, the number the game shows, or null when it can't be read.</summary>
    public static string? Installed()
    {
        try
        {
            var exe = Path.Combine(GameInstall.BinDir, "SpaceEngineers2.exe");
            return File.Exists(exe) ? FileVersionInfo.GetVersionInfo(exe).FileVersion : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>False when either version is unknown.</summary>
    public static bool IsNewer(string? save, string? game) =>
        Version.TryParse(save, out var s) && Version.TryParse(game, out var g) && s > g;
}
