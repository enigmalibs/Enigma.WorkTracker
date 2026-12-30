using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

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
    /// Returns how many follow-ups were deleted; a failure deletes none.
    /// </summary>
    Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
