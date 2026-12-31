using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Views.Projects;

/// <summary>The form of an item with a name and a description, for the dialogs of a project and of a topic.</summary>
public partial class NamedEditorView : UserControl
{
    /// <summary>Defines the <see cref="NamePlaceholder"/> property.</summary>
    public static readonly StyledProperty<string?> NamePlaceholderProperty =
        AvaloniaProperty.Register<NamedEditorView, string?>(nameof(NamePlaceholder));

    /// <summary>Defines the <see cref="Field"/> property.</summary>
    public static readonly StyledProperty<Control?> FieldProperty =
        AvaloniaProperty.Register<NamedEditorView, Control?>(nameof(Field));

    public NamedEditorView()
    {
        InitializeComponent();
    }

    /// <summary>What an empty name says.</summary>
    public string? NamePlaceholder
    {
        get => GetValue(NamePlaceholderProperty);
        set => SetValue(NamePlaceholderProperty, value);
    }

    /// <summary>A field of its own the item has, shown between the name and the description.</summary>
    public Control? Field
    {
        get => GetValue(FieldProperty);
        set => SetValue(FieldProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Once laid out: the name is what a new item needs first. The dialog would focus one of its buttons,
        // Cancel as long as there is no name.
        Dispatcher.UIThread.Post(() => NameEditor.Focus(), DispatcherPriority.Loaded);
    }
}
