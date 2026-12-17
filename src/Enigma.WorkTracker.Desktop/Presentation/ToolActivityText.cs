using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>What the chat shows while the assistant uses a tool, and once it is done.</summary>
public static class ToolActivityText
{
    private const string WorkTrackerPrefix = "mcp__worktracker__";

    private static readonly Dictionary<string, (string Running, string Done)> Labels = new(StringComparer.Ordinal)
    {
        ["list_projects"] = ("Reading your projects…", "Read your projects"),
        ["create_project"] = ("Creating a project…", "Created a project"),
        ["update_project"] = ("Updating a project…", "Updated a project"),
        ["delete_project"] = ("Deleting a project…", "Deleted a project"),
        ["create_topic"] = ("Creating a topic…", "Created a topic"),
        ["get_topic"] = ("Reading a topic…", "Read a topic"),
        ["update_topic"] = ("Updating a topic…", "Updated a topic"),
        ["delete_topic"] = ("Deleting a topic…", "Deleted a topic"),
        ["list_tasks"] = ("Looking at your tasks…", "Looked at your tasks"),
        ["get_task"] = ("Reading a task…", "Read a task"),
        ["create_task"] = ("Creating a task…", "Created a task"),
        ["update_task"] = ("Updating a task…", "Updated a task"),
        ["delete_tasks"] = ("Deleting tasks…", "Deleted tasks"),
        ["list_follow_ups"] = ("Looking at your follow-ups…", "Looked at your follow-ups"),
        ["get_follow_up"] = ("Reading a follow-up…", "Read a follow-up"),
        ["create_follow_up"] = ("Logging a follow-up…", "Logged a follow-up"),
        ["update_follow_up"] = ("Updating a follow-up…", "Updated a follow-up"),
        ["append_to_follow_up"] = ("Adding to a follow-up…", "Added to a follow-up"),
        ["delete_follow_ups"] = ("Deleting follow-ups…", "Deleted follow-ups"),
        ["get_reminders"] = ("Checking what needs attention…", "Checked what needs attention"),
        ["list_tags"] = ("Looking at your tags…", "Looked at your tags"),
        ["save_pdf"] = ("Making a PDF…", "Made a PDF"),
        ["ask_user"] = ("Asking you a question…", "Asked you a question"),

        // Claude Code's built-in tools, offered when file access is on.
        ["Read"] = ("Reading a file…", "Read a file"),
        ["Write"] = ("Writing a file…", "Wrote a file"),
        ["Edit"] = ("Editing a file…", "Edited a file"),
        ["NotebookEdit"] = ("Editing a file…", "Edited a file"),
        ["Glob"] = ("Searching files…", "Searched files"),
        ["Grep"] = ("Searching files…", "Searched files"),
        ["Bash"] = ("Running a command…", "Ran a command"),
        ["PowerShell"] = ("Running a command…", "Ran a command"),
        ["WebSearch"] = ("Searching the web…", "Searched the web"),
        ["WebFetch"] = ("Reading a web page…", "Read a web page"),
        ["Task"] = ("Working with a sub-agent…", "Worked with a sub-agent"),
    };

    /// <summary>The running and finished labels of a tool, by its name as Claude Code reports it.</summary>
    public static (string Running, string Done) For(string toolName)
    {
        ArgumentNullException.ThrowIfNull(toolName);

        string name = toolName.StartsWith(WorkTrackerPrefix, StringComparison.Ordinal) ? toolName[WorkTrackerPrefix.Length..] : toolName;
        if (Labels.TryGetValue(name, out (string Running, string Done) labels))
        {
            return labels;
        }

        string plain = name.Replace('_', ' ');
        return (plain, plain);
    }
}
