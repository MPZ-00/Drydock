using Drydock.Core;

namespace Drydock.Tests;

public class GameContentTests
{
    [GameFact]
    public void Cached_content_matches_a_fresh_scan()
    {
        var fresh = GameContent.Load(GameInstall.RootDir, useCache: false);
        GameContent.Load(GameInstall.RootDir); // writes the cache if it is missing or stale
        var cached = GameContent.Load(GameInstall.RootDir);

        Assert.Equal(fresh.Items.Items.OrderBy(i => i.Guid), cached.Items.Items.OrderBy(i => i.Guid));
        var consumables = Guid.Parse("935c5b3c-e735-49c4-9b61-62c16df1764a");
        var character = Guid.Parse("4cc16aab-0c8b-4196-9a2d-0d8bc33fe89e");
        Assert.Equal(fresh.SlotName(consumables), cached.SlotName(consumables));
        Assert.Equal(25, cached.Rules(character, consumables)?.MaxMass);
        Assert.Equal(5, cached.Rules(character, consumables)?.MaxStacks);
    }
}

public sealed class ItemIconTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("drydock-icons-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    string Def(string folder)
    {
        var dir = Directory.CreateDirectory(Path.Combine(_dir, folder)).FullName;
        var def = Path.Combine(dir, "Thing.def");
        File.WriteAllText(def, "{}");
        return def;
    }

    [Fact]
    public void The_icon_folder_next_to_the_definition_wins()
    {
        var def = Def("Medikit");
        Directory.CreateDirectory(Path.Combine(_dir, "Medikit", "Icon"));
        File.WriteAllText(Path.Combine(_dir, "Medikit", "Icon", "Medikit_Icon.png"), "");
        Assert.Equal(Path.Combine(_dir, "Medikit", "Icon", "Medikit_Icon.png"), ItemCatalog.FindIcon(def));
    }

    [Fact]
    public void Several_icons_and_none_named_for_the_item_takes_the_plainest()
    {
        var def = Def("Datapads");
        var icons = Directory.CreateDirectory(Path.Combine(_dir, "Datapads", "Icons")).FullName;
        File.WriteAllText(Path.Combine(icons, "Datapad_Encrypted_Icon_200.png"), "");
        File.WriteAllText(Path.Combine(icons, "Datapad_Icon_200.png"), "");
        Assert.Equal(Path.Combine(icons, "Datapad_Icon_200.png"), ItemCatalog.FindIcon(def));
    }

    [Fact]
    public void Items_in_a_subfolder_use_the_groups_picture()
    {
        var def = Def(Path.Combine("Items", "Datapads", "Manuals", "Booklet"));
        var icons = Directory.CreateDirectory(Path.Combine(_dir, "Items", "Datapads", "Icons")).FullName;
        File.WriteAllText(Path.Combine(icons, "Datapad_Icon_200.png"), "");
        Assert.Equal(Path.Combine(icons, "Datapad_Icon_200.png"), ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void The_search_stops_at_the_group_folder()
    {
        var def = Def(Path.Combine("Items", "Ores", "Iron"));
        Directory.CreateDirectory(Path.Combine(_dir, "Items", "Icons"));
        File.WriteAllText(Path.Combine(_dir, "Items", "Icons", "Generic_Icon.png"), "");
        Assert.Null(ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void A_picture_without_icon_in_its_name_is_not_an_icon()
    {
        var def = Def("Datapads");
        File.WriteAllText(Path.Combine(_dir, "Datapads", "Apology.png"), "");
        Assert.Null(ItemCatalog.FindIcon(def));
    }

    [Fact]
    public void The_terminal_icons_cover_items_without_their_own()
    {
        var def = Def(Path.Combine("Components", "Simple", "ElectronicParts"));
        var terminal = Directory.CreateDirectory(Path.Combine(_dir, "MainMenuData", "UI", "Terminal", "Components", "Simple")).FullName;
        File.WriteAllText(Path.Combine(terminal, "Electronic_Parts_Icon.png"), "");
        File.WriteAllText(Path.Combine(terminal, "ChromeCoating_Icon.png"), "");
        Assert.Equal(Path.Combine(terminal, "Electronic_Parts_Icon.png"), ItemCatalog.FindIcon(def, _dir));
    }

    string Terminal(params string[] group) =>
        Directory.CreateDirectory(Path.Combine([_dir, "MainMenuData", "UI", "Terminal", .. group])).FullName;

    [Fact]
    public void A_plural_folder_finds_its_singular_picture()
    {
        var def = Def(Path.Combine("Components", "Simple", "TurbineBlades"));
        var terminal = Terminal("Components", "Simple");
        File.WriteAllText(Path.Combine(terminal, "TurbineBlade_Icon.png"), "");
        Assert.Equal(Path.Combine(terminal, "TurbineBlade_Icon.png"), ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void A_shortened_folder_finds_the_full_name()
    {
        var def = Def(Path.Combine("Components", "Simple", "ConstructionComp"));
        var terminal = Terminal("Components", "Simple");
        File.WriteAllText(Path.Combine(terminal, "ConstructionComponent.png"), "");
        Assert.Equal(Path.Combine(terminal, "ConstructionComponent.png"), ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void Short_names_need_an_exact_match()
    {
        var def = Def(Path.Combine("Components", "Simple", "Wire"));
        File.WriteAllText(Path.Combine(Terminal("Components", "Simple"), "WireHarness.png"), "");
        Assert.Null(ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void A_picture_in_another_terminal_folder_is_found_by_its_exact_name()
    {
        var def = Def(Path.Combine("Items", "Ores", "StoneOre"));
        var terminal = Terminal("Items");
        File.WriteAllText(Path.Combine(terminal, "StoneOre.png"), "");
        Assert.Equal(Path.Combine(terminal, "StoneOre.png"), ItemCatalog.FindIcon(def, _dir));
    }

    [Fact]
    public void A_picture_named_for_one_item_is_not_used_for_another()
    {
        string Add(params string[] path)
        {
            var file = Path.Combine([_dir, .. path]);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "");
            return file;
        }
        var rifle = Add("CharacterTools", "Rifle", "Items", "Rifle_ItemDefinition.def");
        var magazine = Add("Items", "Ammo", "RifleMagazine", "RifleMagazineItem.def");
        var ice = Add("Items", "Ores", "IceOre", "IceOre.def");
        var riflePicture = Add("CharacterTools", "Rifle", "RifleIronSight_Icon.png");
        var magazinePicture = Add("CharacterTools", "Rifle", "RifleMagazine_Icon.png");
        var icePicture = Add("Items", "Ores", "IceOre", "Ice_Icon.png");
        Add("Environment", "Materials", "IceOre_icon.png");

        var icons = ItemCatalog.FindIcons([rifle, magazine, ice], _dir);

        Assert.Equal(riflePicture, icons[rifle]);
        Assert.Equal(magazinePicture, icons[magazine]);
        Assert.Equal(icePicture, icons[ice]);
    }

    [GameFact]
    public void Guns_and_magazines_show_their_own_picture()
    {
        var items = GameContent.Load(GameInstall.RootDir).Items.Items.ToLookup(i => i.Key);
        Assert.EndsWith("RifleIronSight_Icon.png", items["WeaponRifle"].Single().Icon);
        Assert.EndsWith("RifleMagazine_Icon.png", items["AmmoRifleMagazine"].Single().Icon);
        Assert.EndsWith("Pistol_Icon.png", items["WeaponPistol"].Single().Icon);
        Assert.EndsWith("Pistol_Magazine_Icon.png", items["AmmoPistolMagazine"].Single().Icon);
    }

    [GameFact]
    public void Medikit_has_an_icon_from_the_install_and_some_items_have_none()
    {
        var items = GameContent.Load(GameInstall.RootDir).Items.Items;
        var medikit = items.First(i => i.Key.Contains("Medikit", StringComparison.OrdinalIgnoreCase) || i.Name.Contains("Medikit", StringComparison.OrdinalIgnoreCase));
        Assert.EndsWith(".png", medikit.Icon);
        Assert.True(File.Exists(medikit.Icon));
        Assert.Contains(items, i => i.Icon == null);
        var steel = items.First(i => i.Key.Contains("SteelPlate", StringComparison.OrdinalIgnoreCase) || i.Name == "Steel Plate");
        Assert.NotNull(steel.Icon);
    }
}
