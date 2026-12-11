namespace Drydock.App.ViewModels;

/// <summary>A divider in the save picker naming where the saves below it come from. Never selectable. The first has no line above it.</summary>
public sealed record SaveFolderHeader(string Title, bool First = false);

/// <summary>True for picker headers, so their containers can be disabled.</summary>
public sealed class IsHeaderConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value is SaveFolderHeader;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}
