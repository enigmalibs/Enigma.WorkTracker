using Avalonia;
using Avalonia.Controls.Primitives;
using Enigma.Icons.Phosphor;

namespace Enigma.WorkTracker.Desktop.Controls;

/// <summary>An icon and its label on one line, the content of most buttons. Its look is in <c>Styles/IconLabel.axaml</c>.</summary>
public sealed class IconLabel : TemplatedControl
{
    /// <summary>Defines the <see cref="Icon"/> property.</summary>
    public static readonly StyledProperty<PhosphorIcon> IconProperty =
        AvaloniaProperty.Register<IconLabel, PhosphorIcon>(nameof(Icon));

    /// <summary>Defines the <see cref="Text"/> property.</summary>
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<IconLabel, string?>(nameof(Text));

    public PhosphorIcon Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The label: a button without an automation name of its own is read to the user as its content's string.</summary>
    public override string ToString() => Text ?? string.Empty;
}
