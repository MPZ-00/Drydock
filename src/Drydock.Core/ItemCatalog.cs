using System.Text.Json.Nodes;

namespace Drydock.Core;

/// <param name="Stackable">False for tools, guns and power modules, which the game keeps one per stack.</param>
/// <param name="Divisible">True for ore and ingots, which come in fractions.</param>
/// <param name="Icon">A picture of the item in the game install, when one could be found.</param>
public sealed record ItemInfo(Guid Guid, string Key, string Name, string Kind, string Type, double MassPerUnit, double VolumePerUnit, bool Stackable, bool Divisible, string? Icon = null);

/// <summary>
/// Item definitions from the game's content. definitionsets.vrb says which definitions exist, their runtime type and
/// what they inherit from; the JSON .def files hold the values, merged over their base.
/// </summary>
public sealed class ItemCatalog
{
    // runtime definition types the inventory accepts; anything else in a slot shows up by GUID
    static readonly Dictionary<string, string> ItemKinds = new()
    {
        ["Keen.Game2.Simulation.WorldObjects.Items.ItemDefinition"] = "Item",
        ["Keen.Game2.Simulation.WorldObjects.Items.ResourceContainerItemDefinition"] = "Item",
        ["Keen.Game2.Simulation.WorldObjects.Characters.Consumables.ConsumableDefinition"] = "Consumable",
        ["Keen.Game2.Simulation.WorldObjects.Datapads.DatapadDefinition"] = "Datapad",
        ["Keen.Game2.Simulation.WorldObjects.QuestItems.QuestItemDefinition"] = "Quest",
        ["Keen.Game2.Simulation.WorldObjects.BlockSchematics.BlockSchematicItemDefinition"] = "Schematic",
    };

    readonly Dictionary<Guid, ItemInfo> _byGuid;

    public IReadOnlyCollection<ItemInfo> Items => _byGuid.Values;

    ItemCatalog(Dictionary<Guid, ItemInfo> byGuid) => _byGuid = byGuid;

    internal static ItemCatalog From(IEnumerable<ItemInfo> items) => new(items.ToDictionary(i => i.Guid));

    public ItemInfo? Find(Guid guid) => _byGuid.GetValueOrDefault(guid);

    /// <summary>Find by exact GUID, then by localization key, display name or "name type" like "Iron Ore" (case insensitive).</summary>
    public IReadOnlyList<ItemInfo> Search(string query)
    {
        if (Guid.TryParse(query, out var guid))
            return Find(guid) is { } hit ? [hit] : [];
        var exact = Items.Where(i => Names(i).Any(n => n.Equals(query, StringComparison.OrdinalIgnoreCase))).ToList();
        if (exact.Count > 0)
            return exact;
        return Items.Where(i => Names(i).Any(n => n.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();
    }

    static IEnumerable<string> Names(ItemInfo i) => [i.Key, i.Name, $"{i.Name} {i.Type}"];

    /// <param name="files">The .def file of each definition GUID.</param>
    /// <param name="texts">Localized texts by key.</param>
    /// <param name="contentRoot">The game's Content folder, for the terminal's icons.</param>
    internal static ItemCatalog Build(DefinitionIndex definitions, Dictionary<Guid, string> files, Dictionary<string, string> texts, string? contentRoot = null)
    {
        var resolved = new Dictionary<Guid, JsonObject?>();

        var items = new Dictionary<Guid, ItemInfo>();
        foreach (var def in definitions.All)
        {
            var typeName = def.Type[(def.Type.IndexOf(':') + 1)..];
            if (!ItemKinds.TryGetValue(typeName, out var kind))
                continue;
            var value = Resolve(def.Guid, definitions, files, resolved);
            // abstract bases like DatapadBase have no name of their own
            if (value?["DisplayName"]?.GetValue<string>() is not { Length: > 0 } key)
                continue;
            int flags = StackFlags(value["Flags"]);
            items[def.Guid] = new ItemInfo(
                def.Guid,
                key,
                texts.GetValueOrDefault(key, key),
                kind,
                value["Type"]?.GetValue<string>() ?? kind,
                Number(value, "MassPerUnit"),
                Number(value, "VolumePerUnit"),
                (flags & Stackable) != 0,
                (flags & Divisible) != 0);
        }
        if (contentRoot != null)
        {
            var icons = FindIcons(items.Keys.Where(files.ContainsKey).Select(g => files[g]).ToList(), contentRoot);
            foreach (var (guid, item) in items.ToList())
                items[guid] = item with { Icon = files.TryGetValue(guid, out var file) ? icons[file] : null };
        }
        return new ItemCatalog(items);
    }

    /// <summary>
    /// Pictures for all items at once. One named exactly like an item belongs to that item wherever it lies, so the
    /// rifle's folder gives its magazine picture to the magazine and not to the rifle.
    /// </summary>
    internal static Dictionary<string, string?> FindIcons(IReadOnlyCollection<string> defFiles, string contentRoot)
    {
        // terrain materials outside the item folders have pictures named like ores
        var roots = defFiles.Select(f => Path.GetRelativePath(contentRoot, f).Split(Path.DirectorySeparatorChar)[0]).Distinct(StringComparer.OrdinalIgnoreCase);
        var pictures = roots.Select(r => Path.Combine(contentRoot, r)).Where(Directory.Exists)
            .SelectMany(r => Directory.EnumerateFiles(r, "*icon*.png", SearchOption.AllDirectories))
            .GroupBy(f => Plain(Path.GetFileNameWithoutExtension(f)))
            .Where(g => g.Key.Length > 0 && g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single());
        var named = new Dictionary<string, string>();
        foreach (var file in defFiles)
            if (pictures.TryGetValue(ItemName(file), out var picture))
                named[file] = picture;
        var taken = named.Values.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return defFiles.ToDictionary(f => f, f => named.GetValueOrDefault(f) ?? FindIcon(f, contentRoot, taken));
    }

    // RifleMagazineItem, ItemGatlingAmmo and Rifle_ItemDefinition are the item behind a picture without those words
    static string ItemName(string defFile) =>
        Plain(Path.GetFileNameWithoutExtension(defFile)).Replace("definition", "").Replace("item", "");

    /// <summary>
    /// The released game has no map from an item's icon GUID to its file (that lives in the editor's meta files),
    /// so this looks for a PNG named like an icon in or next to the item's definition folder.
    /// </summary>
    /// <param name="taken">Pictures that belong to other items.</param>
    internal static string? FindIcon(string defFile, string? contentRoot = null, IReadOnlySet<string>? taken = null)
    {
        var item = Path.GetFileNameWithoutExtension(defFile);
        var dir = Path.GetDirectoryName(defFile)!;
        return OwnIcon(dir, item, taken) ?? (contentRoot == null ? null : TerminalIcon(defFile, contentRoot) ?? GroupIcon(dir, item, contentRoot, taken));
    }

    // Datapads/Manuals/Booklet items share the picture in Datapads/Icons; the walk stops at Items/<group>
    static string? GroupIcon(string dir, string item, string contentRoot, IReadOnlySet<string>? taken)
    {
        for (var up = Path.GetDirectoryName(dir); up != null; up = Path.GetDirectoryName(up))
        {
            var rel = Path.GetRelativePath(contentRoot, up);
            if (rel.StartsWith("..", StringComparison.Ordinal) || rel.Split(Path.DirectorySeparatorChar).Length < 2)
                return null;
            if (OwnIcon(up, item, taken) is { } icon)
                return icon;
        }
        return null;
    }

    // the terminal keeps icons in a copy of the content layout: Components/Simple/SteelPlate -> Terminal/Components/Simple/SteelPlate.png
    static string? TerminalIcon(string defFile, string contentRoot)
    {
        var itemDir = Path.GetRelativePath(contentRoot, Path.GetDirectoryName(defFile)!);
        if (itemDir.StartsWith("..", StringComparison.Ordinal) || Path.GetDirectoryName(itemDir) is not { Length: > 0 } group)
            return null;
        var terminal = Path.Combine(contentRoot, "MainMenuData", "UI", "Terminal");
        if (!Directory.Exists(terminal))
            return null;
        var name = Plain(Path.GetFileName(itemDir));
        var dir = Path.Combine(terminal, group);
        if (Directory.Exists(dir) && Closest(Directory.EnumerateFiles(dir, "*.png"), name, loose: true) is { } near)
            return near;
        // the terminal doesn't always mirror the content layout: Items/Ores/StoneOre -> Terminal/Items/StoneOre.png
        return Closest(Directory.EnumerateFiles(terminal, "*.png", SearchOption.AllDirectories), name, loose: false);
    }

    /// <summary>
    /// An exact name, then singular against plural (TurbineBlades, TurbineBlade_Icon), then with <paramref name="loose"/>
    /// one name starting the other (ConstructionComp, ConstructionComponent). A guess has to be the only candidate.
    /// </summary>
    static string? Closest(IEnumerable<string> files, string name, bool loose)
    {
        var named = files.Select(f => (File: f, Name: Plain(Path.GetFileNameWithoutExtension(f)))).ToList();
        if (named.FirstOrDefault(f => f.Name == name).File is { } exact)
            return exact;
        var singular = named.Where(f => f.Name.TrimEnd('s') == name.TrimEnd('s')).ToList();
        if (singular.Count == 1)
            return singular[0].File;
        if (!loose || name.Length < 8)
            return null;
        var prefixed = named.Where(f => f.Name.Length >= 8 && (f.Name.StartsWith(name, StringComparison.Ordinal) || name.StartsWith(f.Name, StringComparison.Ordinal))).ToList();
        return prefixed.Count == 1 ? prefixed[0].File : null;
    }

    static string Plain(string name) =>
        new string(name.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant().Replace("icon", "");

    static string? OwnIcon(string dir, string item, IReadOnlySet<string>? taken)
    {
        var subfolders = new[] { "Icon", "Icons" }.Select(f => Path.Combine(dir, f)).Where(Directory.Exists).ToList();
        var inSubfolders = subfolders.SelectMany(f => Directory.EnumerateFiles(f, "*.png"))
            .Where(f => taken?.Contains(f) != true).ToList();
        var named = inSubfolders.Concat(Directory.EnumerateFiles(dir, "*.png"))
            .Where(f => Path.GetFileName(f).Contains("icon", StringComparison.OrdinalIgnoreCase) && taken?.Contains(f) != true).ToList();
        return named.FirstOrDefault(f => item.Contains(Path.GetFileNameWithoutExtension(f).Replace("_Icon", "", StringComparison.OrdinalIgnoreCase), StringComparison.OrdinalIgnoreCase))
            // none named for this item: the shortest name is the most general picture, a plain datapad over the encrypted one
            ?? named.OrderBy(f => Path.GetFileName(f).Length).FirstOrDefault()
            ?? (inSubfolders.Count == 1 ? inSubfolders[0] : null);
    }

    // the game's ItemStackFlags
    const int Stackable = 1, Divisible = 2, PresetNormal = 3;

    /// <summary>"Stackable, Divisible", "PresetNormal" or a number. A definition without the field is treated as normal.</summary>
    static int StackFlags(JsonNode? node)
    {
        if (node is not JsonValue value)
            return PresetNormal;
        if (value.TryGetValue<int>(out int number))
            return number;
        int flags = 0;
        foreach (var name in value.ToString().Split(',', StringSplitOptions.TrimEntries))
            flags |= name switch { "Stackable" => Stackable, "Divisible" => Divisible, "PresetNormal" => PresetNormal, _ => 0 };
        return flags;
    }

    /// <summary>A definition's $Value with its base chain merged underneath, top-level fields only.</summary>
    static JsonObject? Resolve(Guid guid, DefinitionIndex definitions, Dictionary<Guid, string> files, Dictionary<Guid, JsonObject?> cache)
    {
        if (cache.TryGetValue(guid, out var hit))
            return hit;
        cache[guid] = null; // guards against inheritance cycles
        JsonObject? own = null;
        if (files.TryGetValue(guid, out var file) && JsonNode.Parse(File.ReadAllText(file))?["$Value"] is JsonObject v)
            own = v;
        JsonObject? merged = null;
        if (definitions.Find(guid) is { BaseGuid: var b } && b != Guid.Empty && Resolve(b, definitions, files, cache) is { } baseValue)
            merged = (JsonObject)baseValue.DeepClone();
        if (own != null)
        {
            merged ??= new JsonObject();
            foreach (var (name, node) in own)
                merged[name] = node?.DeepClone();
        }
        return cache[guid] = merged;
    }

    static double Number(JsonObject o, string name) =>
        o[name] is JsonValue v && v.TryGetValue<double>(out var d) ? d : 0;
}
