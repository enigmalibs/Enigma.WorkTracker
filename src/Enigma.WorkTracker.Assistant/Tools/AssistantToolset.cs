namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// The tool services the in-process MCP server offers the model, handed over as one unit to its container.
/// </summary>
/// <param name="Workspace">Reading and changing projects and topics.</param>
/// <param name="Data">Reading and changing tasks, follow-ups, reminders and tags.</param>
/// <param name="Files">Working with files, while file access is on.</param>
public sealed record AssistantToolset(IAssistantWorkspaceToolService Workspace, IAssistantToolService Data, IAssistantFileToolService Files);
