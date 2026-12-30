using System;
using System.ComponentModel;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Enigma.WorkTracker.Assistant.Mcp;

/// <summary>
/// The twenty-three tools the in-process MCP server offers the model, each a thin layer over one service of the
/// <see cref="AssistantToolset"/>: <see cref="IAssistantWorkspaceToolService"/> for projects and topics,
/// <see cref="IAssistantToolService"/> for tasks, follow-ups, reminders and tags, <see cref="IAssistantFileToolService"/>
/// for <c>save_pdf</c>; <c>ask_user</c> only checks its question, which the page shows from the call itself:
/// the result is the DTO as camelCase JSON, a problem the model can correct comes back as an error result
/// with its message. Every deletion is logged.
/// </summary>
[McpServerToolType]
public sealed partial class WorkTrackerMcpTools
{
    private const string DateHint = "A date as yyyy-MM-dd.";

    private const string OccurredAtHint = "When it happened, in local time: yyyy-MM-dd when only the day is known, yyyy-MM-ddTHH:mm with the time.";

    private const string StatusHint = "Idea, Todo, InProgress, Waiting, Blocked, ToTest, Done or Cancelled.";

    internal const string KindHint = "General, Meeting, PhoneCall, Email, Message, ClientVisit, Development, Bug, Repair, Test, Review, Documentation, Research, Decision, Deployment, Administrative, Training, Support or Planning.";

    private const string PriorityHint = "Low, Normal, High or Urgent.";

    private const string Unchanged = "Omitted fields stay unchanged.";

    private const string CannotBeUndone = "Deletions cannot be undone.";

    // Nulls are left out and text is not escaped: shorter for the model, which pays for every token.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IAssistantWorkspaceToolService _workspace;
    private readonly IAssistantToolService _tools;
    private readonly IAssistantFileToolService _files;
    private readonly ILogger<WorkTrackerMcpTools> _logger;

    public WorkTrackerMcpTools(AssistantToolset toolset, ILogger<WorkTrackerMcpTools> logger)
    {
        ArgumentNullException.ThrowIfNull(toolset);
        _workspace = toolset.Workspace;
        _tools = toolset.Data;
        _files = toolset.Files;
        _logger = logger;
    }

    // ---- Projects and topics

    [McpServerTool(Name = "list_projects")]
    [Description("List the projects in their order, each with its topics in their order and, per topic, how many open tasks, closed tasks and follow-ups it holds. This is where the ids of projects and topics come from. Archived projects and topics are left out unless includeArchived is true.")]
    public Task<CallToolResult> ListProjectsAsync(
        [Description("Also list archived projects and topics.")] bool includeArchived = false,
        CancellationToken cancellationToken = default)
        => RunAsync("list_projects", () => _workspace.ListProjectsAsync(includeArchived, cancellationToken));

    [McpServerTool(Name = "create_project")]
    [Description("Create a project; it is added at the end of the order. Project names are unique, case ignored. Create one only when the user asks for it or agrees to it.")]
    public Task<CallToolResult> CreateProjectAsync(
        [Description("The name, at most 100 characters.")] string name,
        [Description("What the project is about, as markdown.")] string? description = null,
        CancellationToken cancellationToken = default)
        => RunAsync("create_project", () => _workspace.CreateProjectAsync(name, description, cancellationToken));

    [McpServerTool(Name = "update_project")]
    [Description("Rename, describe, archive or unarchive, or move a project. " + Unchanged + " Give at least one; an empty description clears it. An archived project and its topics are hidden in the app until unarchived.")]
    public Task<CallToolResult> UpdateProjectAsync(
        [Description("The project id.")] string projectId,
        [Description("The new name, at most 100 characters.")] string? name = null,
        [Description("The new description, as markdown; an empty string clears it.")] string? description = null,
        [Description("True to archive the project, false to make it active again.")] bool? archived = null,
        [Description("The new place among all projects, archived ones included, counted from 1; a number past the end moves it last.")] int? position = null,
        CancellationToken cancellationToken = default)
        => RunAsync("update_project", () => _workspace.UpdateProjectAsync(
            new UpdateProjectArgs { ProjectId = projectId, Name = name, Description = description, Archived = archived, Position = position },
            cancellationToken));

    [McpServerTool(Name = "delete_project")]
    [Description("Delete a project with all its topics, their tasks and their follow-ups. " + CannotBeUndone + " Prefer archiving; confirm with ask_user first. Returns how many topics, tasks and follow-ups were deleted with it.")]
    public Task<CallToolResult> DeleteProjectAsync(
        [Description("The project id.")] string projectId,
        CancellationToken cancellationToken = default)
        => RunCascadeDeleteAsync("delete_project", () => _workspace.DeleteProjectAsync(projectId, cancellationToken));

    [McpServerTool(Name = "create_topic")]
    [Description("Create a topic in a project; it is added at the end of the project's topics. Topic names are unique within a project, case ignored. Create one only when the user asks for it or agrees to it.")]
    public Task<CallToolResult> CreateTopicAsync(
        [Description("The id of the project the topic belongs to.")] string projectId,
        [Description("The name, at most 100 characters.")] string name,
        [Description("What the topic is about, as markdown.")] string? description = null,
        CancellationToken cancellationToken = default)
        => RunAsync("create_topic", () => _workspace.CreateTopicAsync(projectId, name, description, cancellationToken));

    [McpServerTool(Name = "get_topic")]
    [Description("Get one topic with its full description, its project and how many open tasks, closed tasks and follow-ups it holds.")]
    public Task<CallToolResult> GetTopicAsync(
        [Description("The topic id.")] string topicId,
        CancellationToken cancellationToken = default)
        => RunAsync("get_topic", () => _workspace.GetTopicAsync(topicId, cancellationToken));

    [McpServerTool(Name = "update_topic")]
    [Description("Rename, describe, archive or unarchive a topic, move it to another project, or move it within its project. " + Unchanged + " Give at least one; an empty description clears it. Its tasks and follow-ups go with it.")]
    public Task<CallToolResult> UpdateTopicAsync(
        [Description("The topic id.")] string topicId,
        [Description("The new name, at most 100 characters.")] string? name = null,
        [Description("The new description, as markdown; an empty string clears it.")] string? description = null,
        [Description("True to archive the topic, false to make it active again.")] bool? archived = null,
        [Description("The id of another project to move the topic to; it is placed last there.")] string? projectId = null,
        [Description("The new place among the topics of its project, archived ones included, counted from 1; a number past the end moves it last.")] int? position = null,
        CancellationToken cancellationToken = default)
        => RunAsync("update_topic", () => _workspace.UpdateTopicAsync(
            new UpdateTopicArgs { TopicId = topicId, Name = name, Description = description, Archived = archived, ProjectId = projectId, Position = position },
            cancellationToken));

    [McpServerTool(Name = "delete_topic")]
    [Description("Delete a topic with its tasks and follow-ups. " + CannotBeUndone + " Prefer archiving; confirm with ask_user first. Returns how many tasks and follow-ups were deleted with it.")]
    public Task<CallToolResult> DeleteTopicAsync(
        [Description("The topic id.")] string topicId,
        CancellationToken cancellationToken = default)
        => RunCascadeDeleteAsync("delete_topic", () => _workspace.DeleteTopicAsync(topicId, cancellationToken));

    // ---- Tasks

    [McpServerTool(Name = "list_tasks")]
    [Description("List tasks, open before closed, then by due date. Filters: project, topic, status, priority, tag, search text. Closed tasks (Done, Cancelled) are left out unless includeClosed is true or a closed status is asked; tasks of archived projects and topics are left out unless topicId is given. Descriptions are cut to 300 characters.")]
    public Task<CallToolResult> ListTasksAsync(
        [Description("Only tasks of this project, by id.")] string? projectId = null,
        [Description("Only tasks of this topic, by id.")] string? topicId = null,
        [Description("Only tasks with this status: " + StatusHint)] string? status = null,
        [Description("Only tasks with this priority: " + PriorityHint)] string? priority = null,
        [Description("Only tasks carrying this tag.")] string? tag = null,
        [Description("Text to find in the title, description, requester or tags.")] string? search = null,
        [Description("Also list Done and Cancelled tasks.")] bool includeClosed = false,
        CancellationToken cancellationToken = default)
        => RunAsync("list_tasks", () => _tools.ListTasksAsync(
            new ListTasksArgs { ProjectId = projectId, TopicId = topicId, Status = status, Priority = priority, Tag = tag, Search = search, IncludeClosed = includeClosed },
            cancellationToken));

    [McpServerTool(Name = "get_task")]
    [Description("Get one task by id, with its full description, its topic and its project.")]
    public Task<CallToolResult> GetTaskAsync(
        [Description("The task id.")] string taskId,
        CancellationToken cancellationToken = default)
        => RunAsync("get_task", () => _tools.GetTaskAsync(taskId, cancellationToken));

    [McpServerTool(Name = "create_task")]
    [Description("Create a task in a topic. Always choose its kind. Status defaults to Todo and priority to Normal. The due date is yyyy-MM-dd. Tags are short words, stored lower-case; reuse existing ones (list_tags).")]
    public Task<CallToolResult> CreateTaskAsync(
        [Description("The id of the topic the task belongs to.")] string topicId,
        [Description("The title, at most 200 characters.")] string title,
        [Description("What the task is about: " + KindHint)] string kind,
        [Description("Details, as markdown.")] string? description = null,
        [Description(StatusHint)] string? status = null,
        [Description(PriorityHint)] string? priority = null,
        [Description("Who asked for it.")] string? requester = null,
        [Description(DateHint)] string? dueDate = null,
        [Description("The tags of the task.")] string[]? tags = null,
        CancellationToken cancellationToken = default)
        => RunAsync("create_task", () => _tools.CreateTaskAsync(
            new CreateTaskArgs { TopicId = topicId, Title = title, Kind = kind, Description = description, Status = status, Priority = priority, Requester = requester, DueDate = dueDate, Tags = tags },
            cancellationToken));

    [McpServerTool(Name = "update_task")]
    [Description("Change fields of a task. " + Unchanged + " An empty string clears description, requester or dueDate; tags replaces all the tags and an empty list removes them; topicId moves the task to another topic.")]
    public Task<CallToolResult> UpdateTaskAsync(
        [Description("The task id.")] string taskId,
        [Description("The new title.")] string? title = null,
        [Description("The new description, as markdown.")] string? description = null,
        [Description(StatusHint)] string? status = null,
        [Description(PriorityHint)] string? priority = null,
        [Description("Who asked for it.")] string? requester = null,
        [Description(DateHint)] string? dueDate = null,
        [Description("All the tags of the task, replacing the current ones.")] string[]? tags = null,
        [Description("The id of another topic to move the task to.")] string? topicId = null,
        [Description("The new kind: " + KindHint)] string? kind = null,
        CancellationToken cancellationToken = default)
        => RunAsync("update_task", () => _tools.UpdateTaskAsync(
            new UpdateTaskArgs { TaskId = taskId, Title = title, Description = description, Status = status, Priority = priority, Kind = kind, Requester = requester, DueDate = dueDate, Tags = tags, TopicId = topicId },
            cancellationToken));

    [McpServerTool(Name = "delete_tasks")]
    [Description("Delete tasks by id (1 to 100 per call). " + CannotBeUndone + " Confirm with ask_user before deleting more than one. Returns the deleted tasks and the ids not found.")]
    public Task<CallToolResult> DeleteTasksAsync(
        [Description("The ids of the tasks to delete.")] string[] ids,
        CancellationToken cancellationToken = default)
        => RunDeleteAsync("delete_tasks", () => _tools.DeleteTasksAsync(ids, cancellationToken));

    // ---- Follow-ups

    [McpServerTool(Name = "list_follow_ups")]
    [Description("List follow-ups, newest first. Filters: project, topic, date range, search text. Descriptions are cut to 300 characters unless includeDescriptions is true; then they are complete and at most 50 follow-ups are listed. Follow-ups of archived projects and topics are left out unless topicId is given.")]
    public Task<CallToolResult> ListFollowUpsAsync(
        [Description("Only follow-ups of this project, by id.")] string? projectId = null,
        [Description("Only follow-ups of this topic, by id.")] string? topicId = null,
        [Description("The first day, inclusive, as yyyy-MM-dd.")] string? from = null,
        [Description("The last day, inclusive, as yyyy-MM-dd.")] string? to = null,
        [Description("Text to find in the title or description.")] string? search = null,
        [Description("Return complete descriptions (at most 50 follow-ups), for a report or a summary over time.")] bool includeDescriptions = false,
        CancellationToken cancellationToken = default)
        => RunAsync("list_follow_ups", () => _tools.ListFollowUpsAsync(
            new ListFollowUpsArgs { ProjectId = projectId, TopicId = topicId, From = from, To = to, Search = search, IncludeDescriptions = includeDescriptions },
            cancellationToken));

    [McpServerTool(Name = "get_follow_up")]
    [Description("Get one follow-up with its full markdown description, its topic and its project. occurredAt is yyyy-MM-ddTHH:mm when the time is known (precision Exact), yyyy-MM-dd otherwise (precision Day, or Approximate for an estimated date).")]
    public Task<CallToolResult> GetFollowUpAsync(
        [Description("The follow-up id.")] string followUpId,
        CancellationToken cancellationToken = default)
        => RunAsync("get_follow_up", () => _tools.GetFollowUpAsync(followUpId, cancellationToken));

    [McpServerTool(Name = "create_follow_up")]
    [Description("Record a follow-up in a topic: a call, a meeting, a decision, a note. Always choose its kind. occurredAt is yyyy-MM-dd, or yyyy-MM-ddTHH:mm when the time is known. Set approximate to true when the user is unsure of the day; the time is then dropped.")]
    public Task<CallToolResult> CreateFollowUpAsync(
        [Description("The id of the topic the follow-up belongs to.")] string topicId,
        [Description("The title, at most 200 characters.")] string title,
        [Description(OccurredAtHint)] string occurredAt,
        [Description("What happened: " + KindHint)] string kind,
        [Description("True when the date is an estimate.")] bool approximate = false,
        [Description("What happened, who took part, what was said, as markdown.")] string? description = null,
        CancellationToken cancellationToken = default)
        => RunAsync("create_follow_up", () => _tools.CreateFollowUpAsync(
            new CreateFollowUpArgs { TopicId = topicId, Title = title, OccurredAt = occurredAt, Approximate = approximate, Kind = kind, Description = description },
            cancellationToken));

    [McpServerTool(Name = "update_follow_up")]
    [Description("Change fields of a follow-up. " + Unchanged + " With occurredAt, the date and its precision are recomputed (approximate counts as false when omitted). With approximate alone, the day is kept: true makes it an estimate, false makes an estimated day a known one. description replaces the whole body; an empty string clears it. topicId moves the follow-up to another topic.")]
    public Task<CallToolResult> UpdateFollowUpAsync(
        [Description("The follow-up id.")] string followUpId,
        [Description("The new title.")] string? title = null,
        [Description(OccurredAtHint)] string? occurredAt = null,
        [Description("True when the date is an estimate, false when it is known.")] bool? approximate = null,
        [Description("The whole new markdown description; an empty string clears it.")] string? description = null,
        [Description("The id of another topic to move the follow-up to.")] string? topicId = null,
        [Description("The new kind: " + KindHint)] string? kind = null,
        CancellationToken cancellationToken = default)
        => RunAsync("update_follow_up", () => _tools.UpdateFollowUpAsync(
            new UpdateFollowUpArgs { FollowUpId = followUpId, Title = title, OccurredAt = occurredAt, Approximate = approximate, Kind = kind, Description = description, TopicId = topicId },
            cancellationToken));

    [McpServerTool(Name = "append_to_follow_up")]
    [Description("Append markdown at the end of a follow-up's description without rewriting the rest.")]
    public Task<CallToolResult> AppendToFollowUpAsync(
        [Description("The follow-up id.")] string followUpId,
        [Description("The markdown to add at the end.")] string markdown,
        CancellationToken cancellationToken = default)
        => RunAsync("append_to_follow_up", () => _tools.AppendToFollowUpAsync(followUpId, markdown, cancellationToken));

    [McpServerTool(Name = "delete_follow_ups")]
    [Description("Delete follow-ups by id (1 to 100 per call). " + CannotBeUndone + " Confirm with ask_user before deleting more than one. Returns the deleted follow-ups and the ids not found.")]
    public Task<CallToolResult> DeleteFollowUpsAsync(
        [Description("The ids of the follow-ups to delete.")] string[] ids,
        CancellationToken cancellationToken = default)
        => RunDeleteAsync("delete_follow_ups", () => _tools.DeleteFollowUpsAsync(ids, cancellationToken));

    // ---- Reminders and tags

    [McpServerTool(Name = "get_reminders")]
    [Description("List what needs attention now (overdue tasks, tasks due today or soon, blocked, urgent or to-test tasks, tasks waiting for too long), most severe first. Narrow it to a project, a topic or a tag.")]
    public Task<CallToolResult> GetRemindersAsync(
        [Description("Only reminders of this project, by id.")] string? projectId = null,
        [Description("Only reminders of this topic, by id.")] string? topicId = null,
        [Description("Only reminders of tasks carrying this tag.")] string? tag = null,
        CancellationToken cancellationToken = default)
        => RunAsync("get_reminders", () => _tools.GetRemindersAsync(projectId, topicId, tag, cancellationToken));

    [McpServerTool(Name = "list_tags")]
    [Description("List every tag in use with the number of tasks carrying it, most used first.")]
    public Task<CallToolResult> ListTagsAsync(CancellationToken cancellationToken = default)
        => RunAsync("list_tags", () => _tools.ListTagsAsync(cancellationToken));

    // ---- Files and questions

    [McpServerTool(Name = "save_pdf")]
    [Description("Print an HTML file to a PDF file with a headless browser. Write the report as a self-contained HTML file first (inline CSS, no external resources): the browser has no network access and reads no other file than the images, fonts, style sheets and scripts in the HTML file's folder. A relative path is taken from the files folder. Only works while the user has turned on file access; in app-folder mode both files must be inside the Enigma Work Tracker folder. Returns the PDF's full path and size.")]
    public Task<CallToolResult> SavePdfAsync(
        [Description("The HTML file to print, .html or .htm.")] string htmlPath,
        [Description("The PDF file to write, ending with .pdf; replaced if it exists.")] string pdfPath,
        CancellationToken cancellationToken = default)
        => RunAsync("save_pdf", () => _files.SavePdfAsync(htmlPath, pdfPath, cancellationToken));

    [McpServerTool(Name = AssistantQuestion.ToolName)]
    [Description("Show the user a question with 2 to 6 options to click, when they must choose between a few known answers: which item you mean, a confirmation (for example \"Delete them\" / \"Keep them\"), a format. One question per turn. After calling it, end your turn without repeating the question; the user's answer (the label they clicked, or their own words) arrives as their next message. For an open question, ask in plain text instead.")]
    public CallToolResult AskUser(
        [Description("The question, at most 300 characters.")] string question,
        [Description("2 to 6 options with distinct labels, in the order to show.")] QuestionOptionArgs[] options,
        [Description("True to let the user pick several options; their answer is then the chosen labels separated by commas.")] bool multiSelect = false)
    {
        try
        {
            AssistantQuestion.Validate(question, options, multiSelect);
            return Result(AssistantQuestion.AskedResult, isError: false);
        }
        catch (AssistantToolException exception)
        {
            return Result(exception.Message, isError: true);
        }
    }

    private Task<CallToolResult> RunDeleteAsync(string tool, Func<Task<DeleteResult>> operation)
        => RunAsync(tool, async () =>
        {
            DeleteResult result = await operation().ConfigureAwait(false);
            LogDeleted(tool, result.Deleted.Count, string.Join(", ", result.Deleted.Select(item => item.Id)), result.NotFound.Count);
            return result;
        });

    private Task<CallToolResult> RunCascadeDeleteAsync(string tool, Func<Task<CascadeDeleteResult>> operation)
        => RunAsync(tool, async () =>
        {
            CascadeDeleteResult result = await operation().ConfigureAwait(false);
            LogCascadeDeleted(tool, result.Id, result.Topics, result.Tasks, result.FollowUps);
            return result;
        });

    private async Task<CallToolResult> RunAsync<T>(string tool, Func<Task<T>> operation)
    {
        try
        {
            T result = await operation().ConfigureAwait(false);
            return Result(JsonSerializer.Serialize(result, Json), isError: false);
        }
        catch (AssistantToolException exception)
        {
            return Result(exception.Message, isError: true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // What the model gets leaves this computer: the application's own words, but not the message of a database
            // or of the system inside them, which may name a server, a user or a folder. The log has it all.
            LogToolFailed(exception, tool);
            return Result(
                exception is ReportedException { InnerException: null }
                    ? $"The operation failed: {exception.Message}"
                    : "The operation failed. The application's log has the details.",
                isError: true);
        }
    }

    private static CallToolResult Result(string text, bool isError) => new()
    {
        Content = [new TextContentBlock { Text = text }],
        IsError = isError,
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "The assistant tool {Tool} deleted {Deleted} item(s) [{Ids}]; {NotFound} id(s) not found.")]
    private partial void LogDeleted(string tool, int deleted, string ids, int notFound);

    [LoggerMessage(Level = LogLevel.Information, Message = "The assistant tool {Tool} deleted {Id} with {Topics} topic(s), {Tasks} task(s) and {FollowUps} follow-up(s).")]
    private partial void LogCascadeDeleted(string tool, string id, int topics, int tasks, int followUps);

    [LoggerMessage(Level = LogLevel.Error, Message = "The assistant tool {Tool} failed.")]
    private partial void LogToolFailed(Exception exception, string tool);
}
