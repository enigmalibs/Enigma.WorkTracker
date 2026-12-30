using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class WorkspaceExchangerTests
{
    private readonly FakeExchange _exchange = new();
    private readonly FakeFormDialog _dialogs = new();
    private readonly FakePathPicker _picker = new() { Choice = "/data/work.export" };
    private readonly RecordingFeedback _feedback = new();
    private readonly WorkspaceExchanger _exchanger;

    public WorkspaceExchangerTests() => _exchanger = new WorkspaceExchanger(_exchange, _dialogs, _picker, _feedback);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnExport_WritesTheSelectionToTheChosenFile()
    {
        await _exchanger.ExportAsync(Ct);

        Assert.Equal(["Export"], _dialogs.Titles);
        Assert.Equal([("/data/work.export", 1)], _exchange.Exports);
        Assert.Equal([("Success", "Exported 1 project to work.export.")], _feedback.Shown);
    }

    [Fact]
    public async Task AnExportWithoutAFile_AsksAgain_AndWritesNothing()
    {
        _picker.Choice = null;
        _dialogs.Presses = 2;

        await _exchanger.ExportAsync(Ct);

        Assert.Empty(_exchange.Exports);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public async Task NothingToExport_IsSaid_WithoutADialog()
    {
        _exchange.Data = WorkspaceData.Empty;

        await _exchanger.ExportAsync(Ct);

        Assert.Empty(_dialogs.Titles);
        Assert.Equal([("Info", "There is nothing to export.")], _feedback.Shown);
    }

    [Fact]
    public async Task ARefusedExport_EndsWithTheReason_AndNotOnTheForm()
    {
        _exchange.Failure = new DomainValidationException("A name is too long.");
        _dialogs.Presses = 2;

        await _exchanger.ExportAsync(Ct);

        Assert.Equal([("Error", "The export failed: A name is too long.")], _feedback.Shown);
        Assert.Null(_dialogs.Form?.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnImportOverExistingItems_IsConfirmedFirst(bool confirms)
    {
        _exchange.Existing = [.. _exchange.Data.Projects.Select(project => project.Id)];
        _feedback.Confirms = confirms;

        Assert.Equal(confirms, await _exchanger.ImportAsync(Ct));

        Assert.Equal(["Update existing items"], _feedback.Confirmations);
        Assert.Equal(confirms ? 1 : 0, _exchange.Imports);
    }

    [Fact]
    public async Task ARefusedImport_ShowsWhyOnTheForm()
    {
        _exchange.Failure = new DomainValidationException("The name is already used.");

        Assert.False(await _exchanger.ImportAsync(Ct));

        Assert.Equal("The name is already used.", _dialogs.Form?.Error);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public async Task AnImportThatStopsHalfWay_HasThePageReloaded()
    {
        _exchange.Failure = new StorageException("disk full");

        Assert.True(await _exchanger.ImportAsync(Ct));

        Assert.Equal([("Error", "The import stopped: disk full. Import the file again to finish it.")], _feedback.Shown);
    }

    [Fact]
    public async Task AFileThatCannotBeRead_IsShown_WithoutADialog()
    {
        _exchange.ReadFailure = new ExchangeFileException("not an export");

        Assert.False(await _exchanger.ImportAsync(Ct));

        Assert.Empty(_dialogs.Titles);
        Assert.Equal([("Error", "The file could not be imported: not an export")], _feedback.Shown);
    }

    private sealed class FakeExchange : IWorkspaceExchangeService
    {
        public WorkspaceData Data { get; set; } = WorkspaceData.Empty with { Projects = [Entities.Project("ERP")] };

        public HashSet<Guid> Existing { get; set; } = [];

        /// <summary>Thrown by an export or an import.</summary>
        public Exception? Failure { get; set; }

        public Exception? ReadFailure { get; set; }

        public List<(string Path, int Items)> Exports { get; } = [];

        public int Imports { get; private set; }

        public Task<WorkspaceData> ReadWorkspaceAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);

        public Task ExportAsync(string filePath, WorkspaceData data, CancellationToken cancellationToken = default)
        {
            if (Failure is { } failure)
            {
                return Task.FromException(failure);
            }

            Exports.Add((filePath, data.Count));
            return Task.CompletedTask;
        }

        public Task<ImportFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default)
            => ReadFailure is { } failure ? Task.FromException<ImportFile>(failure) : Task.FromResult(new ImportFile(Data, Existing));

        public Task<ImportResult> ImportAsync(WorkspaceData data, CancellationToken cancellationToken = default)
        {
            if (Failure is { } failure)
            {
                return Task.FromException<ImportResult>(failure);
            }

            Imports++;
            return Task.FromResult(new ImportResult(new ExchangeCounts(0, 0, 0, 0), new ExchangeCounts(1, 0, 0, 0)));
        }
    }
}
