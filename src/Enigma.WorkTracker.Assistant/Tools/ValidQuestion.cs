using System.Collections.Generic;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>A question checked by <see cref="AssistantQuestion.Validate"/>: trimmed, within the limits.</summary>
public sealed record ValidQuestion(string Question, IReadOnlyList<QuestionOptionArgs> Options, bool MultiSelect);
