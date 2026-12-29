using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Reads, validates and changes follow-ups.</summary>
public interface IFollowUpService
{
    /// <summary>
    /// The follow-ups <paramref name="query"/> selects (a null query is <c>new FollowUpQuery()</c>), newest first:
    /// by <see cref="FollowUp.OccurredAt"/>, then <see cref="FollowUp.CreatedAt"/>, both descending.
    /// </summary>
    Task<IReadOnlyList<FollowUp>> GetAllAsync(FollowUpQuery? query = null, CancellationToken cancellationToken = default);

    Task<FollowUp?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<FollowUp> CreateAsync(FollowUpDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Replaces the editable fields; another <see cref="FollowUpDraft.TopicId"/> moves the follow-up.</summary>
    Task<FollowUp> UpdateAsync(Guid id, FollowUpDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Adds a blank line, then <paramref name="markdown"/>, at the end of the description.</summary>
    Task<FollowUp> AppendDescriptionAsync(Guid id, string markdown, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every follow-up of <paramref name="ids"/> that exists; unknown ids and duplicates are ignored.
    /// Returns how many follow-ups were deleted.
    /// </summary>
    Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="IFollowUpService"/>.</summary>
public sealed class FollowUpService : IFollowUpService
{
    private readonly IWorkTrackerStore _store;
    private readonly IDataChangeNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly DataWriteLock _writeLock;

    public FollowUpService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)
    {
        _store = store;
        _notifier = notifier;
        _time = time;
        _writeLock = writeLock;
    }

    public async Task<IReadOnlyList<FollowUp>> GetAllAsync(FollowUpQuery? query = null, CancellationToken cancellationToken = default)
    {
        query ??= new FollowUpQuery();
        IReadOnlyList<FollowUp> followUps = await _store.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Project> projects = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        TopicIndex index = new(topics, projects);

        string? search = DomainRules.TrimToNull(query.Search);
        bool includeArchived = query.IncludeArchived || query.TopicId is not null;

        return
        [
            .. followUps
                .Where(f => query.TopicId is not { } topicId || f.TopicId == topicId)
                .Where(f => query.ProjectId is not { } projectId || index.ProjectIdOf(f.TopicId) == projectId)
                .Where(f => query.From is not { } from || DateOnly.FromDateTime(f.OccurredAt) >= from)
                .Where(f => query.To is not { } to || DateOnly.FromDateTime(f.OccurredAt) <= to)
                .Where(f => search is null
                    || f.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    || (f.Description?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false))
                .Where(f => includeArchived || !index.IsUnderArchived(f.TopicId))
                .OrderByDescending(f => f.OccurredAt)
                .ThenByDescending(f => f.CreatedAt),
        ];
    }

    public Task<FollowUp?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _store.FollowUps.GetAsync(id, cancellationToken);

    public async Task<FollowUp> CreateAsync(FollowUpDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        FollowUp followUp;
        try
        {
            FollowUpDraft clean = await ValidateAsync(draft, cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _time.GetUtcNow();
            followUp = new FollowUp
            {
                Id = EntityId.New(now),
                TopicId = clean.TopicId,
                OccurredAt = clean.OccurredAt,
                Precision = clean.Precision,
                Kind = clean.Kind,
                Title = clean.Title,
                Description = clean.Description,
                CreatedAt = now,
                UpdatedAt = now,
            };
            await _store.FollowUps.InsertAsync(followUp, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.FollowUp, DataChangeKind.Created, followUp.Id);
        return followUp;
    }

    public async Task<FollowUp> UpdateAsync(Guid id, FollowUpDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        FollowUp updated;
        try
        {
            FollowUp existing = await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
            FollowUpDraft clean = await ValidateAsync(draft, cancellationToken).ConfigureAwait(false);
            updated = existing with
            {
                TopicId = clean.TopicId,
                OccurredAt = clean.OccurredAt,
                Precision = clean.Precision,
                Kind = clean.Kind,
                Title = clean.Title,
                Description = clean.Description,
                UpdatedAt = _time.GetUtcNow(),
            };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.FollowUp, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task<FollowUp> AppendDescriptionAsync(Guid id, string markdown, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            throw new DomainValidationException("The text to append is empty.");
        }

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        FollowUp updated;
        try
        {
            FollowUp existing = await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
            string body = (existing.Description ?? string.Empty).TrimEnd('\r', '\n');
            string description = body.Length == 0 ? markdown : body + "\n\n" + markdown;
            List<string> errors = [];
            DomainRules.RequireLength(errors, "The description", description, DomainLimits.FollowUpDescriptionMaxLength, required: false);
            if (errors.Count > 0)
            {
                throw new DomainValidationException(errors);
            }

            updated = existing with { Description = description, UpdatedAt = _time.GetUtcNow() };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.FollowUp, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!await _store.FollowUps.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
            {
                throw UnknownFollowUp(id);
            }
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.FollowUp, DataChangeKind.Deleted, id);
    }

    public async Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return 0;
        }

        List<Guid> deleted = [];
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (Guid id in ids.Distinct())
            {
                if (await _store.FollowUps.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
                {
                    deleted.Add(id);
                }
            }
        }
        finally
        {
            _writeLock.Release();

            // Also after a storage failure: the follow-ups deleted before it are gone and the lists must follow.
            foreach (Guid id in deleted)
            {
                _notifier.Notify(DataEntityKind.FollowUp, DataChangeKind.Deleted, id);
            }
        }

        return deleted.Count;
    }

    private static KeyNotFoundException UnknownFollowUp(Guid id) => new($"No follow-up has the id {id:D}.");

    private async Task<FollowUp> GetExistingAsync(Guid id, CancellationToken cancellationToken)
        => await _store.FollowUps.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownFollowUp(id);

    private async Task SaveAsync(FollowUp followUp, CancellationToken cancellationToken)
    {
        if (!await _store.FollowUps.UpdateAsync(followUp, cancellationToken).ConfigureAwait(false))
        {
            throw UnknownFollowUp(followUp.Id);
        }
    }

    private async Task<FollowUpDraft> ValidateAsync(FollowUpDraft draft, CancellationToken cancellationToken)
    {
        FollowUpDraft clean = draft with
        {
            Title = draft.Title?.Trim() ?? string.Empty,
            Description = DomainRules.BlankToNull(draft.Description),
            OccurredAt = DomainRules.NormalizeOccurredAt(draft.OccurredAt, draft.Precision),
        };

        List<string> errors = [];
        DomainRules.RequireLength(errors, "The title", clean.Title, DomainLimits.TitleMaxLength, required: true);
        DomainRules.RequireLength(errors, "The description", clean.Description, DomainLimits.FollowUpDescriptionMaxLength, required: false);
        if (!Enum.IsDefined(clean.Precision))
        {
            errors.Add("The date precision is not valid.");
        }

        if (!Enum.IsDefined(clean.Kind))
        {
            errors.Add("The kind is not valid.");
        }

        if (clean.OccurredAt.Year is < DomainLimits.MinFollowUpYear or > DomainLimits.MaxFollowUpYear)
        {
            errors.Add(string.Create(CultureInfo.InvariantCulture, $"The date must be between {DomainLimits.MinFollowUpYear} and {DomainLimits.MaxFollowUpYear}."));
        }

        if (await _store.Topics.GetAsync(clean.TopicId, cancellationToken).ConfigureAwait(false) is null)
        {
            errors.Add("The topic does not exist.");
        }

        return errors.Count > 0 ? throw new DomainValidationException(errors) : clean;
    }
}
