using Drydock.Core;

namespace Drydock.Tests;

public class PlayersTests
{
    [SaveFact]
    public void Single_player_save_has_one_host()
    {
        var list = PlayerList.Read(Path.GetDirectoryName(TestGame.SavePath)!)!;
        var p = Assert.Single(list.Players);
        Assert.True(p.IsHost);
        Assert.Equal(1, p.Number);
        Assert.Equal(p.Identity, list.Host);
    }

    [MpSaveFact]
    public void Host_is_one_and_others_count_from_two()
    {
        var list = PlayerList.Read(Path.GetDirectoryName(TestGame.MpSavePath)!)!;
        Assert.Equal(2, list.Players.Count);
        Assert.Equal(1, list.Players.Single(p => p.IsHost).Number);
        Assert.Equal(2, list.Players.Single(p => !p.IsHost).Number);
        Assert.All(list.Players, p => Assert.False(string.IsNullOrEmpty(p.User)));
    }

    [Fact]
    public void Missing_session_file_reads_as_null() =>
        Assert.Null(PlayerList.Read(Directory.CreateTempSubdirectory("drydock-players-").FullName));

    [Fact]
    public void Guess_numbers_several_characters_without_a_host()
    {
        var list = PlayerList.Guess([5, 7]);
        Assert.Null(list.Host);
        Assert.Equal([1, 2], list.Players.Select(p => p.Number));
        Assert.True(PlayerList.Guess([5]).Players.Single().IsHost);
    }
}
