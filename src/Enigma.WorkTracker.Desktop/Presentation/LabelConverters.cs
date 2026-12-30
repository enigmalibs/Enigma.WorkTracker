using Avalonia.Data.Converters;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary><see cref="DisplayText"/> for bindings, where the value itself is written in the markup.</summary>
public static class LabelConverters
{
    public static IValueConverter TaskStatus { get; } = new FuncValueConverter<TaskItemStatus?, string?>(status => status is { } value ? DisplayText.Label(value) : null);
}
