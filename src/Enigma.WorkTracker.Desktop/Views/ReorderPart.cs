using System;
using Avalonia;
using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Views;

/// <summary>
/// Marks, in the templates of a list whose rows are reordered by dragging, the parts the gesture needs. The
/// templates can then change shape without breaking it.
/// </summary>
public static class ReorderPart
{
    /// <summary>The list whose rows are dragged. Lists can be nested: a row belongs to the nearest one.</summary>
    public static readonly AttachedProperty<bool> IsListProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsList", typeof(ReorderPart));

    /// <summary>What a press starts a drag of its row on, its buttons aside. Its data context is the row's node.</summary>
    public static readonly AttachedProperty<bool> IsHandleProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsHandle", typeof(ReorderPart));

    /// <summary>What a row shows of its node, without the gaps a drag opens above and below it.</summary>
    public static readonly AttachedProperty<bool> IsTileProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsTile", typeof(ReorderPart));

    public static bool GetIsList(Control control) => Get(control, IsListProperty);

    public static void SetIsList(Control control, bool value) => Set(control, IsListProperty, value);

    public static bool GetIsHandle(Control control) => Get(control, IsHandleProperty);

    public static void SetIsHandle(Control control, bool value) => Set(control, IsHandleProperty, value);

    public static bool GetIsTile(Control control) => Get(control, IsTileProperty);

    public static void SetIsTile(Control control, bool value) => Set(control, IsTileProperty, value);

    private static bool Get(Control control, AttachedProperty<bool> property)
    {
        ArgumentNullException.ThrowIfNull(control);
        return control.GetValue(property);
    }

    private static void Set(Control control, AttachedProperty<bool> property, bool value)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.SetValue(property, value);
    }
}
