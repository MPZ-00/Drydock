namespace Drydock.Core;

/// <summary>A loaded save with the game content needed to name, check and edit its inventories.</summary>
public sealed partial class World
{
    public string Path { get; }
    public SaveArchive Archive { get; }
    public GameContent Content { get; }
    public IReadOnlyList<Inventory> Inventories { get; }
    public PlayerList Players { get; }

    /// <summary>The host's identity, which also owns the host's grids. Null when the save names no host.</summary>
    public long? Host => Players.Host;

    /// <summary>The session components couldn't be read, so the players were guessed from the characters.</summary>
    public bool PlayersGuessed { get; private init; }

    /// <summary>The save file's size and write time when it was read, to notice the game saving over it.</summary>
    public long LoadedLength { get; }
    public DateTime LoadedWriteTimeUtc { get; }

    readonly Dictionary<Inventory, string> _blockLabels;

    World(string path, SaveArchive archive, GameContent content, PlayerList? players, long length, DateTime writeTime)
    {
        Path = path;
        Archive = archive;
        Content = content;
        Inventories = Inventory.FindAll(archive);
        PlayersGuessed = players == null;
        Players = players ?? PlayerList.Guess(Inventories.Select(i => i.Object).Where(o => o.IsPlayer).Distinct(ReferenceEqualityComparer.Instance)
            .Cast<WorldObject>().Select(o => o.OwnerId).ToList());
        LoadedLength = length;
        LoadedWriteTimeUtc = writeTime;
        _blockLabels = Label(content, Inventories);
    }

    /// <summary>Wraps an archive already read from <paramref name="path"/>. <paramref name="loadedFile"/> must be refreshed before reading.</summary>
    public static World From(string path, SaveArchive archive, GameContent content, FileInfo loadedFile)
    {
        var players = PlayerList.Read(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
        return new World(path, archive, content, players, loadedFile.Length, loadedFile.LastWriteTimeUtc);
    }

    public static World Load(string savePath, GameContent content)
    {
        var file = new FileInfo(savePath);
        file.Refresh();
        return From(savePath, SaveArchive.Load(savePath), content, file);
    }

    /// <summary>The same save after an edit. Inventory indices stay the same since edits never add or remove inventories.</summary>
    public World WithArchive(SaveArchive edited) =>
        new(Path, edited, Content, Players, LoadedLength, LoadedWriteTimeUtc) { PlayersGuessed = PlayersGuessed };

    /// <summary>Whether something, usually the game, wrote the save file after it was loaded.</summary>
    public bool ChangedOnDisk()
    {
        var file = new FileInfo(Path);
        return !file.Exists || file.Length != LoadedLength || file.LastWriteTimeUtc != LoadedWriteTimeUtc;
    }

    internal World WithoutOwner() =>
        new(Path, Archive, Content, new PlayerList(Players.Players.Select(p => p with { IsHost = false }).ToList(), null), LoadedLength, LoadedWriteTimeUtc);

    // grid positions survive the game saving, walk order does not
    static Dictionary<Inventory, string> Label(GameContent content, IReadOnlyList<Inventory> inventories)
    {
        var labels = new Dictionary<Inventory, string>(ReferenceEqualityComparer.Instance);
        var objectIds = new Dictionary<WorldObject, int>(ReferenceEqualityComparer.Instance);
        var withBlock = inventories.Where(i => i.Block != null);
        foreach (var group in withBlock.GroupBy(i => (objectIds.TryAdd(i.Object, objectIds.Count) ? objectIds[i.Object] : objectIds[i.Object], content.Localize(i.Block!))))
        {
            var name = group.Key.Item2;
            var blocks = group.Select(i => i.Position).Distinct()
                .OrderBy(p => p?.X).ThenBy(p => p?.Y).ThenBy(p => p?.Z).ToList();
            foreach (var inv in group)
                labels[inv] = blocks.Count < 2 ? name : $"{name} ({blocks.IndexOf(inv.Position) + 1})";
        }
        return labels;
    }

    /// <summary>The block's name as shown and typed, numbered where one object has several blocks of that name. Empty without a block.</summary>
    public string BlockLabel(Inventory inv) => _blockLabels.GetValueOrDefault(inv, "");

    /// <summary>The player a character belongs to, null for NPCs, grids and characters of no known player.</summary>
    public PlayerInfo? PlayerOf(WorldObject o) => o.IsPlayer ? Players.Find(o.OwnerId) : null;

    public bool IsHost(WorldObject o) => Host != null && PlayerOf(o)?.Identity == Host;

    /// <summary>"Player 2" for a grid of a player other than the host, null otherwise.</summary>
    public string? OwnerLabel(WorldObject o) =>
        o.Kind != ObjectKind.Character && Players.Find(o.OwnerId) is { } p && !(p.IsHost && Host != null) ? $"Player {p.Number}" : null;

    public string ObjectName(WorldObject o) =>
        IsHost(o) ? "player"
        : PlayerOf(o) is { } p ? $"player{p.Number}"
        : o.IsPlayer ? "Character"
        : Content.Localize(o.Name);

    /// <summary>How to name an inventory: player, player:datapads, Aquila/Cargo Container.</summary>
    public string Ref(Inventory inv)
    {
        var name = ObjectName(inv.Object);
        if (inv.Block != null)
            name += "/" + BlockLabel(inv);
        var slot = Content.SlotName(inv.Slot);
        return slot == "main" ? name : $"{name}:{slot}";
    }

    public bool IsYours(WorldObject o) =>
        IsHost(o) || (Host != null && o.OwnerId == Host && o.Kind != ObjectKind.Character);

    public InventoryRules? Rules(Inventory inv) => Content.Rules(inv.Composite, inv.Slot);

    /// <summary>Whether stacks of this item carry their own data (charge, ammo, datapad content) anywhere in the save.</summary>
    public bool HasState(Guid item) =>
        (_stateful ??= Inventories.SelectMany(i => i.Items).Where(s => s.HasMetaData).Select(s => s.Definition).ToHashSet()).Contains(item);

    HashSet<Guid>? _stateful;

    public double Mass(Inventory inv) =>
        inv.Items.Sum(s => (double)(decimal)s.Amount.Value! * (Content.Items.Find(s.Definition)?.MassPerUnit ?? 0));
}
