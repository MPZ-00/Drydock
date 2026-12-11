using System.IO;
using System.Windows;
using System.Windows.Controls;
using Drydock.App.ViewModels;
using Microsoft.Win32;

namespace Drydock.App;

/// <summary>Extra folders whose saves list after the game's: backups, test copies, other installs.</summary>
sealed class SaveFoldersWindow : Window
{
    readonly MainViewModel _vm;
    readonly ListBox _list = new() { MinHeight = 120, Margin = new Thickness(0, 0, 0, 8) };

    public SaveFoldersWindow(MainViewModel vm)
    {
        _vm = vm;
        Title = "Save folders";
        Width = 660;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var add = new Button { Content = "Add...", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
        var remove = new Button { Content = "Remove", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0), IsEnabled = false };
        var close = new Button { Content = "Close", Padding = new Thickness(12, 4, 12, 4), IsCancel = true };
        add.Click += (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "A folder with saves, or one save's folder" };
            if (dialog.ShowDialog(this) != true)
                return;
            _vm.AddSaveFolder(dialog.FolderName);
            Fill();
        };
        remove.Click += (_, _) =>
        {
            if (_list.SelectedItem is ListBoxItem { Tag: string path })
            {
                _vm.RemoveSaveFolder(path);
                Fill();
            }
        };
        _list.SelectionChanged += (_, _) => remove.IsEnabled = _list.SelectedItem != null;
        close.Click += (_, _) => Close();

        Fill();
        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                new TextBlock
                {
                    Text = "Saves in these folders list after the game's own, each under its folder. A folder can hold several saves or be one save.",
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8),
                },
                _list,
                new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { add, remove, close } },
            },
        };
    }

    void Fill()
    {
        _list.Items.Clear();
        foreach (var folder in _vm.SaveFolders)
            _list.Items.Add(new ListBoxItem { Content = Directory.Exists(folder) ? folder : $"{folder} (not found)", Tag = folder });
    }
}
