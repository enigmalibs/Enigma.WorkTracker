using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>Exports projects, topics, tasks and follow-ups to one file, and reads such a file back.</summary>
public interface IWorkspaceExchangeService
{
    /// <summary>
    /// Reads every project, topic, task and follow-up of the store, archived ones included, in the order an export
    /// writes them. An item whose parent is missing is left out.
    /// </summary>
    Task<WorkspaceData> ReadWorkspaceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes <paramref name="data"/> to <paramref name="filePath"/>, replacing the file if it exists. Throws a
    /// <see cref="DomainValidationException"/> when the data is not valid and an <see cref="ExchangeFileException"/>
    /// when the file cannot be written; in both cases no file is left behind.
    /// </summary>
    Task ExportAsync(string filePath, WorkspaceData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads and validates the export file <paramref name="filePath"/> and finds which of its items the store holds.
    /// Throws an <see cref="ExchangeFileException"/> naming the file when it cannot be read or is not valid.
    /// </summary>
    Task<ImportFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes <paramref name="data"/> to the store, matching items by id: an unknown id is created, a stored id is
    /// replaced by the given version (timestamps included); nothing is deleted. An existing project or topic keeps
    /// its position; a new one goes after the existing ones, in the given order. Throws a
    /// <see cref="DomainValidationException"/>, before any write, when the data is not valid or a name is held by
    /// another stored item. Without a transaction: parents are written first, so a failure half-way leaves a valid
    /// tree, and importing the same data again finishes the job.
    /// </summary>
    Task<ImportResult> ImportAsync(WorkspaceData data, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="IWorkspaceExchangeService"/>.</summary>
public sealed class WorkspaceExchangeService : IWorkspaceExchangeService
{
    private const int MaxReportedErrors = 5;

    private readonly IWorkTrackerStore _store;
    private readonly DataWriteLock _writeLock;
    private readonly IDataChangeNotifier _notifier;
    private readonly ILogger<WorkspaceExchangeService> _logger;

    public WorkspaceExchangeService(
        IWorkTrackerStore store,
        DataWriteLock writeLock,
        IDataChangeNotifier notifier,
        ILogger<WorkspaceExchangeService> logger)
    {
        _store = store;
        _writeLock = writeLock;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task<WorkspaceData> ReadWorkspaceAsync(CancellationToken cancellationToken = default)
    {
        WorkspaceData stored;

        // Under the write lock: an export must not see a project deleted half-way.
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            stored = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        HashSet<Guid> projectIds = [.. stored.Projects.Select(p => p.Id)];
        List<Topic> topics = [.. stored.Topics.Where(t => projectIds.Contains(t.ProjectId))];
        HashSet<Guid> topicIds = [.. topics.Select(t => t.Id)];
        WorkspaceData closed = new(
            stored.Projects,
            topics,
            [.. stored.Tasks.Where(t => topicIds.Contains(t.TopicId))],
            [.. stored.FollowUps.Where(f => topicIds.Contains(f.TopicId))]);

        int orphans = stored.Count - closed.Count;
        if (orphans > 0)
        {
            _logger.LogWarning("The export leaves out {Count} items whose project or topic is missing.", orphans);
        }

        return Canonical(closed);
    }

    public async Task ExportAsync(string filePath, WorkspaceData data, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(data);

        IReadOnlyList<string> errors = ExchangeValidator.Validate(data);
        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        WorkspaceData ordered = Canonical(data);
        ExchangeDocument document = new()
        {
            Format = ExchangeFormat.FormatName,
            FormatVersion = ExchangeFormat.CurrentFormatVersion,
            AppVersion = ProductInformation.Version,
            Projects = [.. ordered.Projects],
            Topics = [.. ordered.Topics],
            Tasks = [.. ordered.Tasks],
            FollowUps = [.. ordered.FollowUps],
        };

        cancellationToken.ThrowIfCancellationRequested();

        // Not cancellable once started; written aside, then moved over the target, so no half-written file remains.
        string tmp = filePath + ".tmp";
        try
        {
            FileStream stream = new(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, document, ExchangeFormat.SerializerOptions, CancellationToken.None).ConfigureAwait(false);
            }

            File.Move(tmp, filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            TryDelete(tmp);
            throw new ExchangeFileException($"The file {filePath} could not be written: {exception.Message}", exception);
        }

        _logger.LogInformation(
            "Exported {Projects} projects, {Topics} topics, {Tasks} tasks and {FollowUps} follow-ups to {File}.",
            ordered.Projects.Count,
            ordered.Topics.Count,
            ordered.Tasks.Count,
            ordered.FollowUps.Count,
            filePath);
    }

    public async Task<ImportFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        ExchangeDocument document = await ReadDocumentAsync(filePath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(document.Format, ExchangeFormat.FormatName, StringComparison.Ordinal))
        {
            throw new ExchangeFileException($"The file {filePath} is not an {ProductInformation.DisplayName} export.");
        }

        if (document.FormatVersion > ExchangeFormat.CurrentFormatVersion)
        {
            throw new ExchangeFileException(string.Create(
                CultureInfo.InvariantCulture,
                $"The file {filePath} was created by a newer version of {ProductInformation.DisplayName} (format version {document.FormatVersion})."));
        }

        if (document.FormatVersion < 1)
        {
            throw new ExchangeFileException($"The file {filePath} has no valid format version.");
        }

        WorkspaceData data = new(document.Projects ?? [], document.Topics ?? [], document.Tasks ?? [], document.FollowUps ?? []);
        IReadOnlyList<string> errors = ExchangeValidator.Validate(data);
        if (errors.Count > 0)
        {
            string listed = string.Join(" ", errors.Take(MaxReportedErrors));
            string more = errors.Count > MaxReportedErrors
                ? string.Create(CultureInfo.InvariantCulture, $" (and {errors.Count - MaxReportedErrors} more)")
                : string.Empty;
            throw new ExchangeFileException($"The file {filePath} is not valid: {listed}{more}");
        }

        WorkspaceData stored = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
        HashSet<Guid> existing = [];
        existing.UnionWith(Existing(data.Projects.Select(p => p.Id), stored.Projects.Select(p => p.Id)));
        existing.UnionWith(Existing(data.Topics.Select(t => t.Id), stored.Topics.Select(t => t.Id)));
        existing.UnionWith(Existing(data.Tasks.Select(t => t.Id), stored.Tasks.Select(t => t.Id)));
        existing.UnionWith(Existing(data.FollowUps.Select(f => f.Id), stored.FollowUps.Select(f => f.Id)));
        return new ImportFile(data, existing);
    }

    public async Task<ImportResult> ImportAsync(WorkspaceData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        List<WrittenItem> written = [];

        // One lock for the whole import (it is not re-entrant: never call ReadWorkspaceAsync from here).
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            WorkspaceData stored = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
            IReadOnlyList<string> errors = ExchangeValidator.Validate(data);
            if (errors.Count == 0)
            {
                errors = NameClashes(data, stored);
            }

            if (errors.Count > 0)
            {
                throw new DomainValidationException(errors);
            }

            try
            {
                await WriteAsync(data, stored, written, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "The import stopped after writing {Count} items.", written.Count);
                throw;
            }
        }
        finally
        {
            _writeLock.Release();

            // Also after a failure: the items written before it are stored, and the lists must follow.
            foreach (WrittenItem item in written)
            {
                _notifier.Notify(item.Entity, item.Change, item.Id);
            }
        }

        ImportResult result = new(Count(written, DataChangeKind.Created), Count(written, DataChangeKind.Updated));
        _logger.LogInformation("Imported {Created} new items and updated {Updated}.", result.Created.Total, result.Updated.Total);
        return result;
    }

    /// <summary>
    /// The order an export writes: projects in display order; topics project by project, each in display order;
    /// tasks and follow-ups by creation time, then id. Expects closed data.
    /// </summary>
    internal static WorkspaceData Canonical(WorkspaceData data)
    {
        List<Project> projects = ProjectService.Ordered(data.Projects);
        ILookup<Guid, Topic> topicsByProject = data.Topics.ToLookup(t => t.ProjectId);
        return new WorkspaceData(
            projects,
            [.. projects.SelectMany(p => TopicService.Ordered(topicsByProject[p.Id]))],
            [.. data.Tasks.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)],
            [.. data.FollowUps.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id)]);
    }

    private static IEnumerable<Guid> Existing(IEnumerable<Guid> ids, IEnumerable<Guid> storedIds)
    {
        HashSet<Guid> stored = [.. storedIds];
        return ids.Where(stored.Contains);
    }

    // A stored item holding an imported item's name clashes, unless the import replaces that stored item too.
    private static List<string> NameClashes(WorkspaceData data, WorkspaceData stored)
    {
        List<string> errors = [];
        HashSet<Guid> importedProjects = [.. data.Projects.Select(p => p.Id)];
        foreach (Project project in data.Projects)
        {
            if (stored.Projects.Any(p => !importedProjects.Contains(p.Id) && string.Equals(p.Name, project.Name, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add($"A project named \"{project.Name}\" already exists.");
            }
        }

        HashSet<Guid> importedTopics = [.. data.Topics.Select(t => t.Id)];
        Dictionary<Guid, Project> projectsById = data.Projects.ToDictionary(p => p.Id);
        foreach (Topic topic in data.Topics)
        {
            if (stored.Topics.Any(t => !importedTopics.Contains(t.Id)
                && t.ProjectId == topic.ProjectId
                && string.Equals(t.Name, topic.Name, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add($"A topic named \"{topic.Name}\" already exists in the project \"{projectsById[topic.ProjectId].Name}\".");
            }
        }

        return errors;
    }

    private static ExchangeCounts Count(List<WrittenItem> written, DataChangeKind change)
    {
        int Of(DataEntityKind entity) => written.Count(w => w.Entity == entity && w.Change == change);
        return new ExchangeCounts(Of(DataEntityKind.Project), Of(DataEntityKind.Topic), Of(DataEntityKind.Task), Of(DataEntityKind.FollowUp));
    }

    // One write for the whole collection: a failure or a cancellation in it stores none of its items.
    private static async Task SaveAsync<T>(
        IRepository<T> repository,
        IReadOnlyList<T> items,
        Func<T, Guid> idOf,
        DataEntityKind entity,
        List<WrittenItem> written,
        CancellationToken cancellationToken)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlySet<Guid> created = await repository.SaveManyAsync(items, cancellationToken).ConfigureAwait(false);
        written.AddRange(items.Select(idOf).Select(id => new WrittenItem(entity, created.Contains(id) ? DataChangeKind.Created : DataChangeKind.Updated, id)));
    }

    // Parents first: projects, topics, tasks, follow-ups. Each step leaves a valid tree.
    private async Task WriteAsync(WorkspaceData data, WorkspaceData stored, List<WrittenItem> written, CancellationToken cancellationToken)
    {
        await SaveAsync(_store.Projects, PlaceProjects(data, stored), project => project.Id, DataEntityKind.Project, written, cancellationToken).ConfigureAwait(false);
        await SaveAsync(_store.Topics, PlaceTopics(data, stored), topic => topic.Id, DataEntityKind.Topic, written, cancellationToken).ConfigureAwait(false);
        await SaveAsync(_store.Tasks, data.Tasks, task => task.Id, DataEntityKind.Task, written, cancellationToken).ConfigureAwait(false);

        List<FollowUp> followUps = [.. data.FollowUps.Select(f => f with { OccurredAt = DomainRules.NormalizeOccurredAt(f.OccurredAt, f.Precision) })];
        await SaveAsync(_store.FollowUps, followUps, followUp => followUp.Id, DataEntityKind.FollowUp, written, cancellationToken).ConfigureAwait(false);
    }

    // A stored project keeps its place; the others go after the last one.
    private static List<Project> PlaceProjects(WorkspaceData data, WorkspaceData stored)
    {
        Dictionary<Guid, Project> storedProjects = stored.Projects.ToDictionary(p => p.Id);
        int next = stored.Projects.Count == 0 ? 0 : stored.Projects.Max(p => p.SortOrder) + 1;
        List<Project> placed = [];
        foreach (Project project in ProjectService.Ordered(data.Projects))
        {
            placed.Add(project with { SortOrder = storedProjects.TryGetValue(project.Id, out Project? existing) ? existing.SortOrder : next++ });
        }

        return placed;
    }

    // A stored topic keeps its place unless it changes project; the others go after the last one of theirs.
    private static List<Topic> PlaceTopics(WorkspaceData data, WorkspaceData stored)
    {
        Dictionary<Guid, Topic> storedTopics = stored.Topics.ToDictionary(t => t.Id);
        Dictionary<Guid, int> next = [];
        ILookup<Guid, Topic> topicsByProject = data.Topics.ToLookup(t => t.ProjectId);
        List<Topic> placed = [];
        foreach (Topic topic in ProjectService.Ordered(data.Projects).SelectMany(p => TopicService.Ordered(topicsByProject[p.Id])))
        {
            bool staysInPlace = storedTopics.TryGetValue(topic.Id, out Topic? existing) && existing.ProjectId == topic.ProjectId;
            placed.Add(topic with { SortOrder = staysInPlace && existing is not null ? existing.SortOrder : NextTopicSortOrder(next, stored.Topics, topic.ProjectId) });
        }

        return placed;
    }

    // After the stored topics of the project, then counting up.
    private static int NextTopicSortOrder(Dictionary<Guid, int> next, IReadOnlyList<Topic> storedTopics, Guid projectId)
    {
        if (!next.TryGetValue(projectId, out int sortOrder))
        {
            List<Topic> siblings = [.. storedTopics.Where(t => t.ProjectId == projectId)];
            sortOrder = siblings.Count == 0 ? 0 : siblings.Max(t => t.SortOrder) + 1;
        }

        next[projectId] = sortOrder + 1;
        return sortOrder;
    }

    private static async Task<ExchangeDocument> ReadDocumentAsync(string filePath, CancellationToken cancellationToken)
    {
        FileInfo file = new(filePath);
        if (!file.Exists)
        {
            throw new ExchangeFileException($"The file {filePath} does not exist.");
        }

        if (file.Length > ExchangeFormat.MaxFileBytes)
        {
            throw new ExchangeFileException($"The file {filePath} is too large to be an export.");
        }

        ExchangeDocument? document;
        try
        {
            FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                document = await JsonSerializer.DeserializeAsync<ExchangeDocument>(stream, ExchangeFormat.SerializerOptions, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (JsonException exception)
        {
            throw new ExchangeFileException($"The file {filePath} is not a valid export: {exception.Message}", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ExchangeFileException($"The file {filePath} could not be read: {exception.Message}", exception);
        }

        return document ?? throw new ExchangeFileException($"The file {filePath} is not a valid export: it holds no document.");
    }

    private async Task<WorkspaceData> ReadStoreAsync(CancellationToken cancellationToken)
        => new(
            await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await _store.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await _store.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false));

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogDebug(exception, "The temporary file {File} could not be removed.", path);
        }
    }

    /// <summary>One item an import wrote, in the order written: what its change notification says.</summary>
    private readonly record struct WrittenItem(DataEntityKind Entity, DataChangeKind Change, Guid Id);
}
