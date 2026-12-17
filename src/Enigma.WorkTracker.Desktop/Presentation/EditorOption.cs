namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>An entry of a list of choices; <see cref="ToString"/> is what the ComboBox shows.</summary>
public sealed record EditorOption<T>(T Value, string Label)
{
    public override string ToString() => Label;
}
