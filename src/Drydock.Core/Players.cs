using Keen.VRage.Library.Serialization.Binary.Reflection;

namespace Drydock.Core;

/// <param name="User">The platform user id the game stores, null when unknown.</param>
/// <param name="Number">1 for the host, others from 2. Without a host, from 1.</param>
public sealed record PlayerInfo(long Identity, string? User, int Number, bool IsHost);

/// <summary>The players of a save and who hosted it, from its session components.</summary>
public sealed record PlayerList(IReadOnlyList<PlayerInfo> Players, long? Host)
{
    const string SessionFile = "sessioncomponents.vrb";

    public PlayerInfo? Find(long? identity) => identity == null ? null : Players.FirstOrDefault(p => p.Identity == identity);

    /// <summary>Null when the session file is missing or its identities can't be read.</summary>
    public static PlayerList? Read(string saveDir)
    {
        var path = Path.Combine(saveDir, SessionFile);
        if (!File.Exists(path))
            return null;
        SerializedField root;
        try
        {
            root = SaveArchive.ReadRoot(path);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
        // later components fail to parse in current games, the identities come well before them
        var identities = root.Member("Components")?.Members
            .FirstOrDefault(c => c.Member("Type")?.GetShortValueString().EndsWith("IdentitiesSessionComponent", StringComparison.Ordinal) == true)
            ?.Member("ObjectBuilder");
        if (identities == null || identities.HasError || identities.Member("PlayerData") is not { } data)
            return null;

        var players = new List<(long Id, string? User)>();
        foreach (var entry in data.Members)
        {
            var value = entry.Member("$Value");
            if (Id(value?.Member("Identity")) is { } id)
                players.Add((id, value!.Member("User")?.GetShortValueString()));
        }
        long? host = Id(identities.Member("LocalIdentity"));
        return Number(players, players.Any(p => p.Id == host) ? host : null);
    }

    /// <summary>Without session components: one character is the host, several are numbered without one.</summary>
    public static PlayerList Guess(IReadOnlyList<long?> characterOwners)
    {
        var players = characterOwners.Select(o => (o ?? 0, (string?)null)).ToList();
        return Number(players, players.Count == 1 ? players[0].Item1 : null);
    }

    static PlayerList Number(List<(long Id, string? User)> players, long? host)
    {
        int next = host == null ? 1 : 2;
        var list = players.Select(p => p.Id == host ? new PlayerInfo(p.Id, p.User, 1, true) : new PlayerInfo(p.Id, p.User, next++, false)).ToList();
        return new PlayerList(list, host);
    }

    static long? Id(SerializedField? identity) =>
        identity?.Member("_id")?.Value is IConvertible id ? Convert.ToInt64(id) : null;
}
