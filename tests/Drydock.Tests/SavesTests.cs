using Drydock.Core;

namespace Drydock.Tests;

public sealed class SavesTests : IDisposable
{
    readonly string _base = Directory.CreateTempSubdirectory("drydock-saves-").FullName;
    string _root => Path.Combine(_base, "game");
    string _other => Path.Combine(_base, "extra");

    public void Dispose() => Directory.Delete(_base, recursive: true);

    void MakeSave(string name, DateTime written) => MakeSaveIn(_root, name, written);

    static string MakeSaveIn(string parent, string name, DateTime written)
    {
        var dir = Directory.CreateDirectory(Path.Combine(parent, name)).FullName;
        var file = Path.Combine(dir, "savegame.vrb");
        File.WriteAllBytes(file, [1]);
        File.SetLastWriteTime(file, written);
        return dir;
    }

    [Fact]
    public void Extra_folders_follow_the_game_saves_and_keep_their_source()
    {
        MakeSave("Game", new DateTime(2026, 1, 1));
        MakeSaveIn(_other, "Old copy", new DateTime(2026, 3, 1));
        var all = Saves.ListAll([_other], _root);
        Assert.Equal(["Game", "Old copy"], all.Select(s => s.Name));
        Assert.Null(all[0].Source);
        Assert.Equal(_other, all[1].Source);
    }

    [Fact]
    public void A_folder_that_is_a_save_lists_itself()
    {
        var save = MakeSaveIn(_other, "Single", new DateTime(2026, 1, 1));
        var listed = Assert.Single(Saves.ListAll([save], _root));
        Assert.Equal("Single", listed.Name);
        Assert.Equal(save, listed.Dir);
    }

    [Fact]
    public void Dot_folders_are_skipped()
    {
        MakeSaveIn(_other, ".autosaves", new DateTime(2026, 1, 1));
        MakeSaveIn(_other, "Real", new DateTime(2026, 1, 1));
        Assert.Equal(["Real"], Saves.ListAll([_other], _root).Select(s => s.Name));
    }

    [Fact]
    public void A_missing_folder_lists_nothing_and_does_not_throw() =>
        Assert.Empty(Saves.ListAll([Path.Combine(_base, "gone")], Path.Combine(_base, "none")));

    [Fact]
    public void A_save_reachable_twice_lists_once()
    {
        var save = MakeSaveIn(_other, "World", new DateTime(2026, 1, 1));
        var listed = Assert.Single(Saves.ListAll([_other, save], _root));
        Assert.Equal(_other, listed.Source);
    }

    [Fact]
    public void Resolve_numbers_extra_folders_after_the_game_saves()
    {
        MakeSave("Game", new DateTime(2026, 1, 1));
        MakeSaveIn(_other, "Extra", new DateTime(2026, 3, 1));
        Assert.EndsWith(@"Extra\savegame.vrb", Saves.Resolve("2", _root, [_other]));
        Assert.EndsWith(@"Extra\savegame.vrb", Saves.Resolve("extra", _root, [_other]));
    }

    [Fact]
    public void Copy_picks_a_free_name_and_skips_game_backups()
    {
        MakeSave("World", new DateTime(2026, 1, 1));
        var src = MakeSaveIn(_other, "World", new DateTime(2026, 2, 1));
        File.WriteAllBytes(Path.Combine(src, "savegame.vrb"), [2]);
        Directory.CreateDirectory(Path.Combine(src, ".autosaves", "1"));
        Directory.CreateDirectory(Path.Combine(src, "Blobs"));
        File.WriteAllBytes(Path.Combine(src, "Blobs", "b"), [3]);

        var copy = Saves.CopyInto(src, _root);

        Assert.Equal("World (2)", Path.GetFileName(copy));
        Assert.Equal([2], File.ReadAllBytes(Path.Combine(copy, "savegame.vrb")));
        Assert.Equal([3], File.ReadAllBytes(Path.Combine(copy, "Blobs", "b")));
        Assert.False(Directory.Exists(Path.Combine(copy, ".autosaves")));
        Assert.Equal([1], File.ReadAllBytes(Path.Combine(_root, "World", "savegame.vrb")));
    }

    [Fact]
    public void Saves_are_listed_newest_first()
    {
        MakeSave("Old", new DateTime(2026, 1, 1));
        MakeSave("New", new DateTime(2026, 2, 1));
        Assert.Equal(["New", "Old"], Saves.List(_root).Select(s => s.Name));
    }

    [Fact]
    public void Folders_without_a_save_are_skipped()
    {
        MakeSave("Real", new DateTime(2026, 1, 1));
        Directory.CreateDirectory(Path.Combine(_root, "Empty"));
        Assert.Equal(["Real"], Saves.List(_root).Select(s => s.Name));
    }

    [Fact]
    public void Resolve_takes_number_exact_name_and_unique_part()
    {
        MakeSave("Old", new DateTime(2026, 1, 1));
        MakeSave("New", new DateTime(2026, 2, 1));
        Assert.EndsWith(@"New\savegame.vrb", Saves.Resolve("1", _root));
        Assert.EndsWith(@"Old\savegame.vrb", Saves.Resolve("old", _root));
        Assert.EndsWith(@"New\savegame.vrb", Saves.Resolve("ne", _root));
    }

    [Fact]
    public void Resolve_refuses_ambiguous_parts()
    {
        MakeSave("Base A", new DateTime(2026, 1, 1));
        MakeSave("Base B", new DateTime(2026, 2, 1));
        var e = Assert.Throws<FileNotFoundException>(() => Saves.Resolve("Base", _root));
        Assert.Contains("\"Base A\"", e.Message);
    }
}
