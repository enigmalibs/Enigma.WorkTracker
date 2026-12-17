using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Creates, edits and deletes a task in the window's dialog.</summary>
public interface ITaskEditorDialog
{
    /// <summary><see langword="true"/> when a task was created in <paramref name="topicId"/>.</summary>
    Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary><see langword="true"/> when the task was saved or deleted.</summary>
    Task<bool> ShowEditAsync(Guid taskId, CancellationToken cancellationToken = default);
}
