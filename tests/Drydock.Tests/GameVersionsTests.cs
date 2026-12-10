using Drydock.Core;

namespace Drydock.Tests;

public sealed class GameVersionsTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("drydock-versions-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Save_version_comes_from_container_info()
    {
        Assert.Null(GameVersions.Save(_dir));
        File.WriteAllText(Path.Combine(_dir, ".container-info"), """{"$Bundles":{"Game2":"4.2.0.1457","VRage":"4.2.0.1457"}}""");
        Assert.Equal("4.2.0.1457", GameVersions.Save(_dir));
    }

    [Fact]
    public void Broken_container_info_reads_as_unknown()
    {
        File.WriteAllText(Path.Combine(_dir, ".container-info"), "not json");
        Assert.Null(GameVersions.Save(_dir));
    }

    [Theory]
    [InlineData("4.2.0.1457", "4.1.1.90", true)]
    [InlineData("4.0.0.3169", "4.1.1.90", false)]
    [InlineData("4.1.1.90", "4.1.1.90", false)]
    [InlineData(null, "4.1.1.90", false)]
    [InlineData("4.2.0.1457", null, false)]
    [InlineData("garbage", "4.1.1.90", false)]
    public void Newer_compares_versions(string? save, string? game, bool newer) =>
        Assert.Equal(newer, GameVersions.IsNewer(save, game));
}
