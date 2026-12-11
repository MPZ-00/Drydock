using System.Runtime.CompilerServices;
using Drydock.Core;

namespace Drydock.Tests;

/// <summary>Tests run against the locally installed game and a real save; they skip when either is missing.</summary>
static class TestGame
{
    public static string? BinDir { get; private set; }

    /// <summary>DRYDOCK_TEST_SAVE (a savegame.vrb), else the most recently written save.</summary>
    public static string? SavePath { get; } = FindSave();

    /// <summary>DRYDOCK_TEST_MP_SAVE, a savegame.vrb with at least two players.</summary>
    public static string? MpSavePath { get; } = Environment.GetEnvironmentVariable("DRYDOCK_TEST_MP_SAVE") is { Length: > 0 } p ? p : null;

    [ModuleInitializer]
    internal static void Init()
    {
        BinDir = GameInstall.Find();
        if (BinDir != null)
            GameInstall.Register(BinDir);
    }

    /// <summary>Whether the test save holds a stack whose metadata type ends with <paramref name="metadataType"/>.</summary>
    public static bool SaveHas(string metadataType)
    {
        try
        {
            return WorldTests.Loaded.Value.Inventories.SelectMany(i => i.Items)
                .Any(s => s.HasMetaData && s.MetaData!.TypeName().EndsWith(metadataType));
        }
        catch (Exception)
        {
            // a save that doesn't load must fail its tests, not skip them
            return true;
        }
    }

    static string? FindSave()
    {
        if (Environment.GetEnvironmentVariable("DRYDOCK_TEST_SAVE") is { Length: > 0 } explicitPath)
            return explicitPath;
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpaceEngineers2", "AppData", "SaveGames");
        if (!Directory.Exists(root))
            return null;
        return Directory.EnumerateFiles(root, "savegame.vrb", SearchOption.AllDirectories)
            .Where(p => !p.Contains(@"\.autosaves\") && !p.Contains(@"\.backups\"))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }
}

public sealed class GameFactAttribute : FactAttribute
{
    public GameFactAttribute()
    {
        if (TestGame.BinDir == null)
            Skip = "Space Engineers 2 is not installed.";
    }
}

public sealed class SaveFactAttribute : FactAttribute
{
    public SaveFactAttribute()
    {
        if (TestGame.BinDir == null)
            base.Skip = "Space Engineers 2 is not installed.";
        else if (TestGame.SavePath == null)
            base.Skip = "No save found, set DRYDOCK_TEST_SAVE.";
    }

    /// <summary>A metadata type name ending, like ".GunItemMetaData", the test save must hold a stack of.</summary>
    public string? Needs { get; set; }

    public override string? Skip
    {
        // read here, not in the constructor: Needs is set after it runs
        get => base.Skip ?? (Needs != null && !TestGame.SaveHas(Needs)
            ? $"The test save has no {Needs.TrimStart('.')} stack, set DRYDOCK_TEST_SAVE to one that does."
            : null);
        set => base.Skip = value;
    }
}

public sealed class MpSaveFactAttribute : FactAttribute
{
    public MpSaveFactAttribute()
    {
        if (TestGame.BinDir == null)
            Skip = "Space Engineers 2 is not installed.";
        else if (TestGame.MpSavePath == null)
            Skip = "No multiplayer save, set DRYDOCK_TEST_MP_SAVE.";
    }
}
