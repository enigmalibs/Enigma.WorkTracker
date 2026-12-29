using System;
using System.Collections.Generic;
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

/// <summary>A question checked by <see cref="AssistantQuestion.Validate"/>: trimmed, within the limits.</summary>
public sealed record ValidQuestion(string Question, IReadOnlyList<QuestionOptionArgs> Options, bool MultiSelect);

/// <summary>
/// The rules of the <c>ask_user</c> tool: the page shows the question with clickable options, and the
/// user's choice comes back as their next message.
/// </summary>
public static class AssistantQuestion
{
    public const string ToolName = "ask_user";

    public const int MaxQuestionLength = 300;
    public const int MinOptions = 2;
    public const int MaxOptions = 6;
    public const int MaxLabelLength = 80;
    public const int MaxDescriptionLength = 200;

    /// <summary>The tool's result: the turn should end here, and the answer arrives as the next message.</summary>
    public const string AskedResult = "The question is on screen with its options. End your turn now, without repeating the question or the options: the user's answer arrives as their next message.";

    /// <summary>Trims and checks a question; a problem the model can fix is an <see cref="AssistantToolException"/>.</summary>
    public static ValidQuestion Validate(string? question, IReadOnlyList<QuestionOptionArgs>? options, bool multiSelect)
    {
        string text = question?.Trim() ?? string.Empty;
        if (text.Length == 0 || text.Length > MaxQuestionLength)
        {
            throw new AssistantToolException($"The question must have 1 to {MaxQuestionLength} characters.");
        }

        if (options is null || options.Count < MinOptions || options.Count > MaxOptions)
        {
            throw new AssistantToolException($"Give {MinOptions} to {MaxOptions} options. For an open question, ask in plain text instead.");
        }

        List<QuestionOptionArgs> valid = [];
        HashSet<string> labels = new(StringComparer.OrdinalIgnoreCase);
        foreach (QuestionOptionArgs? option in options)
        {
            // The options come from the model's JSON: an entry may be null.
            if (option?.Label?.Trim() is not { Length: > 0 and <= MaxLabelLength } label)
            {
                throw new AssistantToolException($"Each option label must have 1 to {MaxLabelLength} characters.");
            }

            if (!labels.Add(label))
            {
                throw new AssistantToolException($"The option \"{label}\" is given twice; option labels must differ.");
            }

            string? description = string.IsNullOrWhiteSpace(option.Description) ? null : option.Description.Trim();
            if (description is { Length: > MaxDescriptionLength })
            {
                throw new AssistantToolException($"An option description must have at most {MaxDescriptionLength} characters.");
            }

            valid.Add(new QuestionOptionArgs { Label = label, Description = description });
        }

        return new ValidQuestion(text, valid, multiSelect);
    }
}
