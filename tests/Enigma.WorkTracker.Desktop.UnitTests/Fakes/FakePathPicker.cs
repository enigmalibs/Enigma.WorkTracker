using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IPathPicker"/> whose user always chooses <see cref="Choice"/>, or closes the picker when it is null.</summary>
public sealed class FakePathPicker : IPathPicker
{
    public string? Choice { get; set; }

    public Task<string?> PickDataFolderAsync(CancellationToken cancellationToken = default) => Task.FromResult(Choice);

    public Task<string?> PickSqliteFileAsync(CancellationToken cancellationToken = default) => Task.FromResult(Choice);

    public Task<string?> PickClaudeExecutableAsync(CancellationToken cancellationToken = default) => Task.FromResult(Choice);

    public Task<string?> PickExportTargetAsync(CancellationToken cancellationToken = default) => Task.FromResult(Choice);

    public Task<string?> PickImportFileAsync(CancellationToken cancellationToken = default) => Task.FromResult(Choice);
}
