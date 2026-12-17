using Avalonia;
using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Controls;

/// <summary>Renders a markdown string. Wraps the markdown package so that only this control depends on it.</summary>
public partial class MarkdownView : UserControl
{
    public static readonly StyledProperty<string?> MarkdownProperty =
        AvaloniaProperty.Register<MarkdownView, string?>(nameof(Markdown));

    public MarkdownView()
    {
        InitializeComponent();
    }

    public string? Markdown
    {
        get => GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }
}
