using Drydock.Core;

namespace Drydock.Tests;

public class WorldTests
{
    internal static readonly Lazy<World> Loaded = new(() => World.Load(TestGame.SavePath!, GameContent.Load(GameInstall.RootDir)));

    [SaveFact]
    public void Duplicate_blocks_are_numbered_by_position()
    {
        var w = Loaded.Value;
        var labels = w.Inventories.Where(i => i.Block != null).Select(w.BlockLabel).Distinct().ToList();
        Assert.Contains(labels, l => l.EndsWith(" (1)") && labels.Contains(l[..^4] + " (2)"));
    }

    [SaveFact]
    public void Ref_names_the_player_and_slots()
    {
        var w = Loaded.Value;
        var player = w.Inventories.Where(i => w.IsHost(i.Object)).ToList();
        Assert.Contains(player, i => w.Ref(i) == "player");
        Assert.Contains(player, i => w.Ref(i) == "player:consumables");
    }

    [SaveFact]
    public void Player_target_matches_only_the_host()
    {
        var w = Loaded.Value;
        Assert.NotEmpty(w.Match("player"));
        Assert.All(w.Match("player"), n => Assert.True(w.IsHost(w.Inventories[n].Object)));
    }

    static World Mp() => World.Load(TestGame.MpSavePath!, GameContent.Load(GameInstall.RootDir));

    [MpSaveFact]
    public void Second_player_is_player2_and_host_grids_stay_yours()
    {
        var w = Mp();
        Assert.Single(w.Match("player").Select(n => w.Inventories[n].Object).Distinct());
        var other = w.Match("player2").Select(n => w.Inventories[n].Object).Distinct().Single();
        Assert.False(w.IsHost(other));
        Assert.Equal(2, w.PlayerOf(other)!.Number);
        Assert.Contains(w.Inventories, i => i.Object.Kind == ObjectKind.Ship && w.IsYours(i.Object));
    }

    [MpSaveFact]
    public void Other_players_grids_are_labeled()
    {
        var w = Mp();
        foreach (var o in w.Inventories.Select(i => i.Object).Where(o => w.OwnerLabel(o) != null))
            Assert.Matches(@"^Player \d+$", w.OwnerLabel(o)!);
    }

    [SaveFact]
    public void Without_session_components_the_single_player_is_still_found()
    {
        var dir = Directory.CreateTempSubdirectory("drydock-nosession-").FullName;
        File.Copy(TestGame.SavePath!, Path.Combine(dir, "savegame.vrb"));
        var w = World.Load(Path.Combine(dir, "savegame.vrb"), GameContent.Load(GameInstall.RootDir));
        Assert.Contains(w.Inventories, i => w.Ref(i) == "player");
        Assert.NotNull(w.Host);
        Assert.True(w.PlayersGuessed);
    }

    [SaveFact]
    public void WithArchive_keeps_labels_for_unchanged_blocks()
    {
        var w = Loaded.Value;
        var rebuilt = w.WithArchive(new SaveEditor(w.Archive).Build());
        Assert.Equal(w.Inventories.Select(w.Ref), rebuilt.Inventories.Select(rebuilt.Ref));
    }
}
