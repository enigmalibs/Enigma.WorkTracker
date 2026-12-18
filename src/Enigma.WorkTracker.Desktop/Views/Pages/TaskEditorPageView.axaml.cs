using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

public partial class TaskEditorPageView : UserControl
{
    public TaskEditorPageView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Once laid out: the title is what a new task needs first.
        Dispatcher.UIThread.Post(() => TitleEditor.Focus(), DispatcherPriority.Loaded);
    }
}
