using System.ComponentModel;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>One option of an <c>ask_user</c> question, as the model sends it.</summary>
public sealed class QuestionOptionArgs
{
    [Description("The text of the option, 1 to 80 characters; it becomes the user's answer when clicked.")]
    public string Label { get; init; } = string.Empty;

    [Description("An optional explanation shown under the label, at most 200 characters.")]
    public string? Description { get; init; }
}
