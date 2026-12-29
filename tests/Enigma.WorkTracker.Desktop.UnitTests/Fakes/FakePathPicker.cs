using System.Threading.Tasks;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IPathPicker"/> whose user always chooses <see cref="Choice"/>, or closes the picker when it is null.</summary>
public sealed class FakePathPicker : IPathPicker
{
    public string? Choice { get; set; }

    /// <summary>The name the last export was offered.</summary>
    public string? SuggestedName { get; private set; }

    public Task<string?> PickDataFolderAsync() => Task.FromResult(Choice);

    public Task<string?> PickSqliteFileAsync() => Task.FromResult(Choice);

    public Task<string?> PickClaudeExecutableAsync() => Task.FromResult(Choice);

    public Task<string?> PickExportTargetAsync(string suggestedName)
    {
        SuggestedName = suggestedName;
        return Task.FromResult(Choice);
    }

    public Task<string?> PickImportFileAsync() => Task.FromResult(Choice);
}
