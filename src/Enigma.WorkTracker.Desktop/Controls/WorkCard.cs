using Avalonia;
using Avalonia.Input;
using Enigma.Avalonia.Desktop.Controls;

namespace Enigma.WorkTracker.Desktop.Controls;

/// <summary>
/// A settings card for an item of a list — a task, a topic — that opens it on a click and leaves the right
/// click to its context menu.
/// </summary>
/// <remarks>
/// <para>
/// The library's <see cref="SettingsCard"/> runs its command the moment any button is pressed: a right
/// click would open the item instead of its menu, and the press that starts a drag would open it too. This
/// card runs its command on a tap instead (a left press and release in place, which a drag never is), and
/// on Enter or Space when it has the focus.
/// </para>
/// <para>
/// Its look is the library card's (<c>Styles/WorkCard.axaml</c>), plus a <see cref="Details"/> line under
/// the description and an optional drag grip.
/// </para>
/// </remarks>
public class WorkCard : SettingsCard
{
    /// <summary>Defines the <see cref="Details"/> property.</summary>
    public static readonly StyledProperty<object?> DetailsProperty =
        AvaloniaProperty.Register<WorkCard, object?>(nameof(Details));

    /// <summary>Defines the <see cref="ShowsGrip"/> property.</summary>
    public static readonly StyledProperty<bool> ShowsGripProperty =
        AvaloniaProperty.Register<WorkCard, bool>(nameof(ShowsGrip));

    static WorkCard()
    {
        FocusableProperty.OverrideDefaultValue<WorkCard>(true);
    }

    public WorkCard()
    {
        AddHandler(TappedEvent, OnTapped);
    }

    /// <summary>An optional line under the description: chips, captions.</summary>
    public object? Details
    {
        get => GetValue(DetailsProperty);
        set => SetValue(DetailsProperty, value);
    }

    /// <summary>Whether a drag grip is drawn at the card's left edge.</summary>
    public bool ShowsGrip
    {
        get => GetValue(ShowsGripProperty);
        set => SetValue(ShowsGripProperty, value);
    }

    /// <summary>Shows the pressed look for the left button only, and runs nothing.</summary>
    /// <remarks>Deliberately not the base, which runs the command on any press.</remarks>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PseudoClasses.Add(":pressed");
        }
    }

    /// <summary>Enter or Space runs the command, as a click does.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.KeyModifiers == KeyModifiers.None && e.Key is Key.Enter or Key.Space && Execute())
        {
            e.Handled = true;
        }
    }

    /// <summary>Shift+F10 opens the context menu, as the menu key does, on every platform.</summary>
    /// <remarks>Handled here, the platform's own context-menu gesture does not open it a second time.</remarks>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.Shift && ContextMenu is { IsOpen: false } menu)
        {
            menu.Open(this);
            e.Handled = true;
        }

        base.OnKeyUp(e);
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Execute())
        {
            e.Handled = true;
        }
    }

    private bool Execute()
    {
        if (Command is not { } command || !command.CanExecute(CommandParameter))
        {
            return false;
        }

        command.Execute(CommandParameter);
        return true;
    }
}
