using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class HeadlessBrowserPdfConverterTests : IDisposable
{
    private const string Browser = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "worktracker-pdf-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeProcessRunner _runner = new();
    private readonly string _html;
    private readonly string _pdf;

    public HeadlessBrowserPdfConverterTests()
    {
        Directory.CreateDirectory(_folder);
        _html = Path.Combine(_folder, "report.html");
        _pdf = Path.Combine(_folder, "report.pdf");
        File.WriteAllText(_html, "<h1>Report</h1>");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HeadlessBrowserPdfConverter Create(string? browser = Browser, TimeSpan? timeout = null)
        => new(new StubLocator(browser), _runner, NullLogger<HeadlessBrowserPdfConverter>.Instance, timeout ?? TimeSpan.FromSeconds(60));

    /// <summary>Plays the browser: writes the PDF where <c>--print-to-pdf</c> says.</summary>
    private void BrowserWrites(string content)
        => _runner.OnStart = spec => File.WriteAllText(spec.Arguments.Single(argument => argument.StartsWith("--print-to-pdf=", StringComparison.Ordinal))["--print-to-pdf=".Length..], content);

    private static string ValueOf(IEnumerable<string> arguments, string prefix)
        => arguments.Single(argument => argument.StartsWith(prefix, StringComparison.Ordinal))[prefix.Length..];

    [Fact]
    public async Task Converts_InAThrowAwayProfile_ThenReplacesThePdf()
    {
        File.WriteAllText(_pdf, "old");
        BrowserWrites("%PDF-1.7 new");
        _runner.Enqueue([]);

        await Create().ConvertAsync(_html, _pdf, Ct);

        ProcessSpec spec = Assert.Single(_runner.Started);
        Assert.Equal(Browser, spec.FileName);
        string profile = ValueOf(spec.Arguments, "--user-data-dir=");
        string partial = ValueOf(spec.Arguments, "--print-to-pdf=");
        Assert.Equal(
            ["--headless", "--disable-gpu", "--no-first-run", "--no-default-browser-check", "--disable-extensions", "--no-pdf-header-footer", "--user-data-dir=" + profile, "--print-to-pdf=" + partial, new Uri(_html).AbsoluteUri],
            spec.Arguments);
        Assert.Equal(profile, spec.WorkingDirectory);
        Assert.Equal(_folder, Path.GetDirectoryName(partial));
        Assert.Null(spec.StandardInput);
        Assert.Equal("%PDF-1.7 new", File.ReadAllText(_pdf));
        Assert.False(File.Exists(partial));
        Assert.False(Directory.Exists(profile));
        Assert.True(_runner.Processes[0].IsDisposed);
    }

    [Fact]
    public async Task NoBrowser_IsAToolError()
    {
        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => Create(browser: null).ConvertAsync(_html, _pdf, Ct));

        Assert.Equal(HeadlessBrowserPdfConverter.NoBrowserMessage, exception.Message);
        Assert.Empty(_runner.Started);
    }

    [Fact]
    public async Task NoOutput_IsAToolError_AndKeepsThePreviousPdf()
    {
        File.WriteAllText(_pdf, "old");
        _runner.Enqueue([], error: "something broke", exitCode: 1);

        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => Create().ConvertAsync(_html, _pdf, Ct));

        Assert.Equal(HeadlessBrowserPdfConverter.NoOutputMessage, exception.Message);
        Assert.Equal("old", File.ReadAllText(_pdf));
    }

    [Fact]
    public async Task AnEmptyOutput_IsAToolError_AndIsCleanedUp()
    {
        BrowserWrites(string.Empty);
        _runner.Enqueue([]);

        await Assert.ThrowsAsync<AssistantToolException>(() => Create().ConvertAsync(_html, _pdf, Ct));

        Assert.Equal(["report.html"], Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task ABrowserThatHangs_IsKilled_AfterTheTimeout()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue([], hangAfterLines: true);

        AssistantToolException exception = await Assert.ThrowsAsync<AssistantToolException>(() => Create(timeout: TimeSpan.FromMilliseconds(200)).ConvertAsync(_html, _pdf, Ct));

        Assert.Equal(HeadlessBrowserPdfConverter.TimeoutMessage, exception.Message);
        Assert.True(process.IsKilled);
        Assert.True(process.IsDisposed);
    }

    [Fact]
    public async Task Cancellation_KillsTheBrowser_AndPropagates()
    {
        FakeProcessRunner.FakeProcess process = _runner.Enqueue([], hangAfterLines: true);
        using CancellationTokenSource cancellation = new(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().ConvertAsync(_html, _pdf, cancellation.Token));

        Assert.True(process.IsKilled);
    }

    [Fact]
    public async Task ARealBrowser_MakesAPdf()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("WORKTRACKER_TEST_BROWSER") == "1", "Set WORKTRACKER_TEST_BROWSER=1 to print with the installed Edge or Chrome.");
        File.WriteAllText(_html, "<!DOCTYPE html><html><head><style>h1 { color: #3355aa; }</style></head><body><h1>Weekly report</h1><p>Three tasks done.</p></body></html>");
        HeadlessBrowserPdfConverter converter = new(new BrowserLocator(), new SystemProcessRunner(), NullLogger<HeadlessBrowserPdfConverter>.Instance);

        await converter.ConvertAsync(_html, _pdf, Ct);

        byte[] bytes = File.ReadAllBytes(_pdf);
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF"u8.ToArray(), bytes[..4]);
    }

    private sealed class StubLocator(string? browser) : IBrowserLocator
    {
        public string? Locate() => browser;
    }
}
