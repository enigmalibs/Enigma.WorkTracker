using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Storage.Json;

/// <summary>
/// <see cref="IWorkTrackerStore"/> over four JSON files in one directory: <c>projects.json</c>,
/// <c>topics.json</c>, <c>tasks.json</c> and <c>follow-ups.json</c>, each an envelope
/// <c>{ "schemaVersion": 1, "items": [...] }</c>.
/// </summary>
public sealed class JsonWorkTrackerStore : IWorkTrackerStore
{
    /// <summary>camelCase, indented, enums as strings.</summary>
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ProjectCollection _projects;
    private readonly TopicCollection _topics;
    private readonly TaskCollection _tasks;
    private readonly FollowUpCollection _followUps;

    public JsonWorkTrackerStore(string directory, ILogger<JsonWorkTrackerStore> logger)
    {
        DataDirectory = Path.GetFullPath(directory);
        _projects = new ProjectCollection(Path.Combine(DataDirectory, "projects.json"), logger);
        _topics = new TopicCollection(Path.Combine(DataDirectory, "topics.json"), logger);
        _tasks = new TaskCollection(Path.Combine(DataDirectory, "tasks.json"), logger);
        _followUps = new FollowUpCollection(Path.Combine(DataDirectory, "follow-ups.json"), logger);
    }

    /// <summary>The directory holding the four files.</summary>
    public string DataDirectory { get; }

    public IProjectRepository Projects => _projects;

    public ITopicRepository Topics => _topics;

    public ITaskRepository Tasks => _tasks;

    public IFollowUpRepository FollowUps => _followUps;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _projects.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await _topics.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await _tasks.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await _followUps.InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        List<IPendingChange> changes = [];
        try
        {
            changes.Add(await _projects.PrepareInsertAsync(data.Projects, cancellationToken).ConfigureAwait(false));
            changes.Add(await _topics.PrepareInsertAsync(data.Topics, cancellationToken).ConfigureAwait(false));
            changes.Add(await _tasks.PrepareInsertAsync(data.Tasks, cancellationToken).ConfigureAwait(false));
            changes.Add(await _followUps.PrepareInsertAsync(data.FollowUps, cancellationToken).ConfigureAwait(false));

            // From here on the four files are only renamed, one after the other.
            cancellationToken.ThrowIfCancellationRequested();
            changes.ForEach(change => change.Commit());
        }
        catch
        {
            foreach (IPendingChange change in changes)
            {
                await change.UndoAsync().ConfigureAwait(false);
            }

            throw;
        }
        finally
        {
            changes.ForEach(change => change.Dispose());
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private sealed class ProjectCollection(string filePath, ILogger logger)
        : JsonFileCollection<Project>(filePath, item => item.Id, logger), IProjectRepository;

    private sealed class TopicCollection(string filePath, ILogger logger)
        : JsonFileCollection<Topic>(filePath, item => item.Id, logger), ITopicRepository
    {
        public Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => GetWhereAsync(topic => topic.ProjectId == projectId, cancellationToken);

        public Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(topic => topic.ProjectId == projectId, cancellationToken);
    }

    private sealed class TaskCollection(string filePath, ILogger logger)
        : JsonFileCollection<TaskItem>(filePath, item => item.Id, logger), ITaskRepository
    {
        public Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => GetWhereAsync(task => task.TopicId == topicId, cancellationToken);

        public Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default)
            => ReadAsync<IReadOnlyList<TaskItem>>(
                items => [.. items.Values.Where(task => includeClosed || !task.Status.IsClosed()).Select(task => task with { Description = null })],
                cancellationToken);

        public Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default)
            => ReadAsync<IReadOnlyList<TaskCount>>(
                items => [.. items.Values.CountBy(task => (task.TopicId, task.Status)).Select(count => new TaskCount(count.Key.TopicId, count.Key.Status, count.Value))],
                cancellationToken);

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(task => task.TopicId == topicId, cancellationToken);
    }

    private sealed class FollowUpCollection(string filePath, ILogger logger)
        : JsonFileCollection<FollowUp>(filePath, item => item.Id, logger), IFollowUpRepository
    {
        public Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => GetWhereAsync(followUp => followUp.TopicId == topicId, cancellationToken);

        public Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default)
            => ReadAsync<IReadOnlyDictionary<Guid, int>>(items => items.Values.CountBy(followUp => followUp.TopicId).ToDictionary(), cancellationToken);

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(followUp => followUp.TopicId == topicId, cancellationToken);
    }
}
