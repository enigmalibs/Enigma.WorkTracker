using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IWorkspaceEditor"/> and <see cref="IWorkspaceExchanger"/> that notes its calls and changes nothing.</summary>
public sealed class FakeWorkspaceEditor : IWorkspaceEditor, IWorkspaceExchanger
{
    /// <summary>The calls, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Thrown by every call.</summary>
    public Exception? Failure { get; set; }

    /// <summary>The id of the item the create calls made; null, a dismissed form, when not set.</summary>
    public Guid? Created { get; set; }

    /// <summary>Whether an import changes the store.</summary>
    public bool Imports { get; set; }

    public Task<Guid?> CreateProjectAsync(CancellationToken cancellationToken = default) => Answer<Guid?>(nameof(CreateProjectAsync), Created);

    public Task<bool> EditProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => Answer(nameof(EditProjectAsync), true);

    public Task<bool> SetProjectArchivedAsync(Guid projectId, bool isArchived, CancellationToken cancellationToken = default) => Answer(nameof(SetProjectArchivedAsync), true);

    public Task<bool> MoveProjectAsync(Guid projectId, int offset, CancellationToken cancellationToken = default) => Answer($"{nameof(MoveProjectAsync)} {offset}", true);

    public Task<bool> DeleteProjectAsync(ProjectOverview project, CancellationToken cancellationToken = default) => Answer(nameof(DeleteProjectAsync), true);

    public Task<Guid?> CreateTopicAsync(Guid projectId, CancellationToken cancellationToken = default) => Answer<Guid?>(nameof(CreateTopicAsync), Created);

    public Task<bool> EditTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => Answer(nameof(EditTopicAsync), true);

    public Task<bool> SetTopicArchivedAsync(Guid topicId, bool isArchived, CancellationToken cancellationToken = default) => Answer(nameof(SetTopicArchivedAsync), true);

    public Task<bool> MoveTopicAsync(Guid topicId, int offset, CancellationToken cancellationToken = default) => Answer($"{nameof(MoveTopicAsync)} {offset}", true);

    public Task<bool> DeleteTopicAsync(TopicOverview topic, CancellationToken cancellationToken = default) => Answer(nameof(DeleteTopicAsync), true);

    public Task ExportAsync(CancellationToken cancellationToken = default) => Answer(nameof(ExportAsync), true);

    public Task<bool> ImportAsync(CancellationToken cancellationToken = default) => Answer(nameof(ImportAsync), Imports);

    private Task<T> Answer<T>(string call, T answer)
    {
        Calls.Add(call);
        return Failure is { } failure ? Task.FromException<T>(failure) : Task.FromResult(answer);
    }
}
