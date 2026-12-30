using Avalonia.Controls;
using Avalonia.Input;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;

namespace Enigma.WorkTracker.Desktop.Views.Settings;

public partial class AssistantSettingsView : UserControl
{
    public AssistantSettingsView()
    {
        InitializeComponent();
    }

    private void OnPathLostFocus(object? sender, FocusChangedEventArgs e) => CommitPath();

    private void OnPathKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitPath();
        }
    }

    private void CommitPath() => (DataContext as AssistantSettingsViewModel)?.CommitPathCommand.Execute(null);
}
