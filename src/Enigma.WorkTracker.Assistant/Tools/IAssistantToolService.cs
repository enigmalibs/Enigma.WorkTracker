using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// What the assistant can do with tasks, follow-ups, reminders and tags, independent of the transport that
/// exposes it. Every problem the model can correct is an <see cref="AssistantToolException"/>.
/// </summary>
public interface IAssistantToolService
{
    /// <summary>The tasks the filters select, in the task service's order; open ones unless closed ones are asked.</summary>
    Task<ListResult<TaskDto>> ListTasksAsync(ListTasksArgs args, CancellationToken cancellationToken = default);

    /// <summary>The task with its whole description.</summary>
    Task<TaskDto> GetTaskAsync(string taskId, CancellationToken cancellationToken = default);

    Task<TaskDto> CreateTaskAsync(CreateTaskArgs args, CancellationToken cancellationToken = default);

    Task<TaskDto> UpdateTaskAsync(UpdateTaskArgs args, CancellationToken cancellationToken = default);

    /// <summary>Deletes 1 to <see cref="AssistantToolService.MaxIds"/> tasks; unknown ids are reported, not fatal.</summary>
    Task<DeleteResult> DeleteTasksAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default);

    /// <summary>The follow-ups the filters select, newest first.</summary>
    Task<ListResult<FollowUpDto>> ListFollowUpsAsync(ListFollowUpsArgs args, CancellationToken cancellationToken = default);

    /// <summary>The follow-up with its whole description.</summary>
    Task<FollowUpDto> GetFollowUpAsync(string followUpId, CancellationToken cancellationToken = default);

    Task<FollowUpDto> CreateFollowUpAsync(CreateFollowUpArgs args, CancellationToken cancellationToken = default);

    Task<FollowUpDto> UpdateFollowUpAsync(UpdateFollowUpArgs args, CancellationToken cancellationToken = default);

    /// <summary>Adds a blank line, then <paramref name="markdown"/>, at the end of the description.</summary>
    Task<FollowUpDto> AppendToFollowUpAsync(string followUpId, string markdown, CancellationToken cancellationToken = default);

    /// <summary>Deletes 1 to <see cref="AssistantToolService.MaxIds"/> follow-ups; unknown ids are reported, not fatal.</summary>
    Task<DeleteResult> DeleteFollowUpsAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default);

    /// <summary>What needs attention now, most severe first, narrowed to a project, a topic or a tag.</summary>
    Task<ListResult<ReminderDto>> GetRemindersAsync(string? projectId, string? topicId, string? tag, CancellationToken cancellationToken = default);

    /// <summary>Every tag in use with the number of tasks carrying it, most used first.</summary>
    Task<ListResult<TagDto>> ListTagsAsync(CancellationToken cancellationToken = default);
}
