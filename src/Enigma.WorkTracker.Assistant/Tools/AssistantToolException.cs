using System;
using Enigma.WorkTracker.Core.Diagnostics;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>A tool call the model can correct: its message is shown to the model as the tool's error.</summary>
public sealed class AssistantToolException : ReportedException
{
    public AssistantToolException(string message)
        : base(message)
    {
    }

    public AssistantToolException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public AssistantToolException()
    {
    }
}
