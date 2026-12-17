using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Creates, edits and deletes a follow-up in the window's dialog.</summary>
public interface IFollowUpEditorDialog
{
    /// <summary><see langword="true"/> when a follow-up was created in <paramref name="topicId"/>.</summary>
    Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary><see langword="true"/> when the follow-up was saved or deleted.</summary>
    Task<bool> ShowEditAsync(Guid followUpId, CancellationToken cancellationToken = default);
}
