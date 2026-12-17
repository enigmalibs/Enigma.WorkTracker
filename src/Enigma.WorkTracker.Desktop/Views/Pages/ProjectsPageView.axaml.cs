using Avalonia.Controls;
using Avalonia.Input;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

public partial class ProjectsPageView : UserControl
{
    public ProjectsPageView()
    {
        InitializeComponent();
    }

    // Compiled bindings have no event-to-command: a double click on a task row opens its editor from here.
    private void OnTaskRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: TaskRowViewModel row } && row.EditCommand.CanExecute(null))
        {
            row.EditCommand.Execute(null);
        }
    }
}
