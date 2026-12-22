using Drydock.Core;

namespace Drydock.App.ViewModels;

/// <summary>The Add item list: every word of a search matches an item's name, key, kind or type.</summary>
public static class CatalogSearch
{
    public static IReadOnlyList<ItemInfo> Find(IEnumerable<ItemInfo> catalog, string query)
    {
        var words = query.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return catalog.Where(i => !IsPlaceholder(i) && words.All(w => Fields(i).Any(f => f.Contains(w, StringComparison.OrdinalIgnoreCase)))).ToList();
    }

    /// <summary>Ore, Component or Schematic, to tell items of one name apart.</summary>
    public static string Label(ItemInfo item) => item.Kind == "Item" ? item.Type : item.Kind;

    static string[] Fields(ItemInfo i) => [i.Name, i.Key, i.Kind, i.Type];

    // the base every schematic inherits from and a dummy, neither unlocks a real block
    static bool IsPlaceholder(ItemInfo i) => i is { Kind: "Schematic", Key: "BlockSchematic" };
}

/// <summary>Turns an item into its label for the list.</summary>
public sealed class ItemLabelConverter : System.Windows.Data.IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        value is ItemInfo item ? CatalogSearch.Label(item) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}
