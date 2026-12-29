using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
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
        Uri page = new(spec.Arguments[^1]);
        Assert.Equal(HeadlessBrowserPdfConverter.BuildArguments(page, partial, profile), spec.Arguments);
        Assert.EndsWith("/report.html", page.AbsolutePath, StringComparison.Ordinal);
        Assert.Equal(profile, spec.WorkingDirectory);
        Assert.Equal(_folder, Path.GetDirectoryName(partial));
        Assert.Null(spec.StandardInput);
        Assert.Equal("%PDF-1.7 new", File.ReadAllText(_pdf));
        Assert.False(File.Exists(partial));
        Assert.False(Directory.Exists(profile));
        Assert.True(_runner.Processes[0].IsDisposed);
    }

    [Fact]
    public void TheBrowser_ReachesNothingButThePagesServer()
    {
        IReadOnlyList<string> arguments = HeadlessBrowserPdfConverter.BuildArguments(new Uri("http://127.0.0.1:5123/token/report.html"), _pdf, _folder);

        Assert.Equal(
            [
                "--headless", "--disable-gpu", "--no-first-run", "--no-default-browser-check", "--disable-extensions", "--no-pdf-header-footer",
                "--proxy-server=127.0.0.1:5123",
                "--proxy-bypass-list=<-loopback>",
                "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1",
                "--force-webrtc-ip-handling-policy=disable_non_proxied_udp",
                "--user-data-dir=" + _folder,
                "--print-to-pdf=" + _pdf,
                "http://127.0.0.1:5123/token/report.html",
            ],
            arguments);
        Assert.DoesNotContain(arguments, argument => argument.Contains("file:", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ThePage_IsServedWhileTheBrowserRuns_AndNotAfter()
    {
        using HttpClient client = new();
        Uri? page = null;
        string? served = null;
        _runner.OnStart = spec =>
        {
            page = new Uri(spec.Arguments[^1]);
            using HttpResponseMessage response = client.Send(new HttpRequestMessage(HttpMethod.Get, page), Ct);
            using StreamReader reader = new(response.Content.ReadAsStream(Ct));
            served = reader.ReadToEnd();
            File.WriteAllText(ValueOf(spec.Arguments, "--print-to-pdf="), "%PDF-1.7");
        };
        _runner.Enqueue([]);

        await Create().ConvertAsync(_html, _pdf, Ct);

        Assert.Equal("<h1>Report</h1>", served);
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(page, Ct));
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

    /// <summary>A page that frames a local file and calls a server prints without either.</summary>
    [Fact]
    public async Task ARealBrowser_ReachesNeitherAFileNorAServer()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("WORKTRACKER_TEST_BROWSER") == "1", "Set WORKTRACKER_TEST_BROWSER=1 to print with the installed Edge or Chrome.");
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        string server = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
        string secret = Path.Combine(_folder, "secret.txt");
        File.WriteAllText(secret, "secret");
        File.WriteAllText(
            _html,
            $"<!DOCTYPE html><h1>Report</h1><iframe src=\"{new Uri(secret).AbsoluteUri}\"></iframe><img src=\"{server}/pixel.png\">"
            + $"<script>fetch('{server}/fetch').catch(() => {{}}); new Image().src = '{server}/image';</script>");
        HeadlessBrowserPdfConverter converter = new(new BrowserLocator(), new SystemProcessRunner(), NullLogger<HeadlessBrowserPdfConverter>.Instance);

        await converter.ConvertAsync(_html, _pdf, Ct);

        Assert.True(File.Exists(_pdf));
        Assert.False(listener.Pending());
    }

    private sealed class StubLocator(string? browser) : IBrowserLocator
    {
        public string? Locate() => browser;
    }
}
