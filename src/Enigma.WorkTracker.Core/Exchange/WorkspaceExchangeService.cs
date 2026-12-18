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
}

/// <summary>Default <see cref="IWorkspaceExchangeService"/>.</summary>
public sealed class WorkspaceExchangeService : IWorkspaceExchangeService
{
    private const int MaxReportedErrors = 5;

    private readonly IWorkTrackerStore _store;
    private readonly DataWriteLock _writeLock;
    private readonly ILogger<WorkspaceExchangeService> _logger;

    public WorkspaceExchangeService(IWorkTrackerStore store, DataWriteLock writeLock, ILogger<WorkspaceExchangeService> logger)
    {
        _store = store;
        _writeLock = writeLock;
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
            await using (FileStream stream = new(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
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
            await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            document = await JsonSerializer.DeserializeAsync<ExchangeDocument>(stream, ExchangeFormat.SerializerOptions, cancellationToken).ConfigureAwait(false);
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
}
