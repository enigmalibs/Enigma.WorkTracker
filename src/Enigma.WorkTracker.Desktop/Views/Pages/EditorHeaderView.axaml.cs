using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>The top of an editor page: the way back, the actions, why a save was refused, the title and the kind.</summary>
public partial class EditorHeaderView : UserControl
{
    /// <summary>Defines the <see cref="TitlePlaceholder"/> property.</summary>
    public static readonly StyledProperty<string?> TitlePlaceholderProperty =
        AvaloniaProperty.Register<EditorHeaderView, string?>(nameof(TitlePlaceholder));

    public EditorHeaderView()
    {
        InitializeComponent();
    }

    /// <summary>What an empty title says.</summary>
    public string? TitlePlaceholder
    {
        get => GetValue(TitlePlaceholderProperty);
        set => SetValue(TitlePlaceholderProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Once laid out: the title is what a new item needs first.
        Dispatcher.UIThread.Post(() => TitleEditor.Focus(), DispatcherPriority.Loaded);
    }
}
