using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DoraIncidentNotification.ViewModels;
using Microsoft.Win32;

namespace DoraIncidentNotification.Views;

public partial class StartView : UserControl
{
    public StartView()
    {
        InitializeComponent();
    }

    private AppShellViewModel? Shell => DataContext as AppShellViewModel;

    private void OnNewClick(object sender, MouseButtonEventArgs e) => Shell?.StartNewCommand.Execute(null);

    private void OnBrowseClick(object sender, MouseButtonEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Fichiers JSON (*.json)|*.json|Tous les fichiers (*.*)|*.*",
            Title = "Reprendre une notification en cours",
        };

        if (dialog.ShowDialog() == true)
        {
            Shell?.TryLoadFile(dialog.FileName);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            Shell?.TryLoadFile(files[0]);
        }
    }
}
