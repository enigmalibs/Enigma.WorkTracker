using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class AssistantFileToolServiceTests : IDisposable
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-files-" + Guid.NewGuid().ToString("N")));
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "worktracker-outside-" + Guid.NewGuid().ToString("N"));
    private readonly FakeAppSettingsStore _settings = new();
    private readonly FakePdfConverter _converter = new();
    private readonly AssistantFileToolService _service;

    public AssistantFileToolServiceTests()
    {
        _paths.EnsureCreated();
        Directory.CreateDirectory(_outside);
        File.WriteAllText(Path.Combine(_paths.FilesDirectory, "report.html"), "<h1>Report</h1>");
        File.WriteAllText(Path.Combine(_outside, "report.html"), "<h1>Elsewhere</h1>");
        _service = new AssistantFileToolService(_settings, _paths, _converter);
    }

    public void Dispose()
    {
        foreach (string directory in (string[])[_paths.RootDirectory, _outside])
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task UseAsync(AssistantFileAccess access)
        => _settings.SaveAsync(new AppSettings { Assistant = new AssistantSettings { FileAccess = access } }, Ct);

    [Fact]
    public async Task FileAccessOff_IsRefused_AndNothingIsConverted()
    {
        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", "report.pdf", Ct));

        Assert.Equal(AssistantFileToolService.DisabledMessage, exception.Message);
        Assert.Empty(_converter.Calls);
    }

    [Fact]
    public async Task RelativePaths_AreTakenFromTheFilesFolder_AndTheSavedFileIsReturned()
    {
        await UseAsync(AssistantFileAccess.AppDirectory);

        SavedFileDto saved = await _service.SavePdfAsync("report.html", "out/report.pdf", Ct);

        string pdf = Path.Combine(_paths.FilesDirectory, "out", "report.pdf");
        Assert.Equal((Path.Combine(_paths.FilesDirectory, "report.html"), pdf), Assert.Single(_converter.Calls));
        Assert.Equal(new SavedFileDto(pdf, FakePdfConverter.Content.Length), saved);
    }

    [Fact]
    public async Task TheSettingIsReadAtEachCall()
    {
        await UseAsync(AssistantFileAccess.AppDirectory);
        await _service.SavePdfAsync("report.html", "report.pdf", Ct);

        await UseAsync(AssistantFileAccess.None);

        await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", "report.pdf", Ct));
        Assert.Single(_converter.Calls);
    }

    [Fact]
    public async Task AppFolder_RefusesFilesOutsideTheHomeFolder()
    {
        await UseAsync(AssistantFileAccess.AppDirectory);

        AssistantToolException html = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync(Path.Combine(_outside, "report.html"), "report.pdf", Ct));
        AssistantToolException pdf = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", Path.Combine(_outside, "report.pdf"), Ct));
        AssistantToolException escape = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", Path.Combine("..", "..", Path.GetFileName(_outside), "report.pdf"), Ct));

        Assert.All([html, pdf, escape], exception => Assert.Contains("limited to the Enigma Work Tracker folder", exception.Message, StringComparison.Ordinal));
        Assert.Empty(_converter.Calls);
    }

    [Theory]
    [InlineData("data")]
    [InlineData("logs")]
    [InlineData("assistant")]
    public async Task AppFolder_RefusesAPdfInWorkTrackersOwnFolders(string folder)
    {
        await UseAsync(AssistantFileAccess.AppDirectory);

        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", Path.Combine(_paths.RootDirectory, folder, "report.pdf"), Ct));

        Assert.Contains("data, logs or assistant", exception.Message, StringComparison.Ordinal);
        Assert.Empty(_converter.Calls);
    }

    [Fact]
    public async Task AppFolder_RefusesAPdfNamedLikeTheSettingsFile_AtTheRoot()
    {
        await UseAsync(AssistantFileAccess.AppDirectory);

        await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync("report.html", Path.Combine(_paths.RootDirectory, "settings.json.pdf"), Ct));
        SavedFileDto elsewhere = await _service.SavePdfAsync("report.html", Path.Combine(_paths.RootDirectory, "summary.pdf"), Ct);

        Assert.Equal(Path.Combine(_paths.RootDirectory, "summary.pdf"), elsewhere.Path);
    }

    [Fact]
    public async Task Unlimited_AcceptsFilesAnywhere()
    {
        await UseAsync(AssistantFileAccess.Unlimited);

        SavedFileDto saved = await _service.SavePdfAsync(Path.Combine(_outside, "report.html"), Path.Combine(_outside, "report.pdf"), Ct);

        Assert.Equal(Path.Combine(_outside, "report.pdf"), saved.Path);
    }

    [Theory]
    [InlineData("report.txt", "report.pdf", "htmlPath must be an .html or .htm file.")]
    [InlineData("report.html", "report.png", "pdfPath must end with .pdf.")]
    [InlineData("missing.html", "report.pdf", "does not exist")]
    [InlineData(" ", "report.pdf", "htmlPath is required.")]
    public async Task BadPaths_AreRefused_WithAMessageTheModelCanActOn(string html, string pdf, string message)
    {
        await UseAsync(AssistantFileAccess.Unlimited);

        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => _service.SavePdfAsync(html, pdf, Ct));

        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
        Assert.Empty(_converter.Calls);
    }

    [Fact]
    public async Task AnHtmExtension_IsAccepted()
    {
        await UseAsync(AssistantFileAccess.AppDirectory);
        await File.WriteAllTextAsync(Path.Combine(_paths.FilesDirectory, "page.HTM"), "<p>x</p>", Ct);

        SavedFileDto saved = await _service.SavePdfAsync("page.HTM", "page.pdf", Ct);

        Assert.EndsWith("page.pdf", saved.Path, StringComparison.Ordinal);
    }
}
