using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

public partial class FollowUpEditorPageView : UserControl
{
    public FollowUpEditorPageView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Once laid out: the title is what a new follow-up needs first.
        Dispatcher.UIThread.Post(() => TitleEditor.Focus(), DispatcherPriority.Loaded);
    }
}
