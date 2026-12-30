using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Tools;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Assistant.IntegrationTests.Tools;

/// <summary>Real prints with the installed Edge, Chrome or Chromium; skipped unless <c>WORKTRACKER_TEST_BROWSER=1</c>.</summary>
public sealed class LiveBrowserPdfTests : IDisposable
{
    private const string SkipReason = "Set WORKTRACKER_TEST_BROWSER=1 to print with the installed Edge or Chrome.";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "worktracker-pdf-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _html;
    private readonly string _pdf;

    public LiveBrowserPdfTests()
    {
        Directory.CreateDirectory(_folder);
        _html = Path.Combine(_folder, "report.html");
        _pdf = Path.Combine(_folder, "report.pdf");
    }

    private static bool PrintsWithABrowser => Environment.GetEnvironmentVariable("WORKTRACKER_TEST_BROWSER") == "1";

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static HeadlessBrowserPdfConverter CreateConverter()
        => new(new BrowserLocator(), new SystemProcessRunner(), NullLogger<HeadlessBrowserPdfConverter>.Instance);

    [Fact]
    public async Task AReport_BecomesAPdf()
    {
        Assert.SkipUnless(PrintsWithABrowser, SkipReason);
        File.WriteAllText(_html, "<!DOCTYPE html><html><head><style>h1 { color: #3355aa; }</style></head><body><h1>Weekly report</h1><p>Three tasks done.</p></body></html>");

        await CreateConverter().ConvertAsync(_html, _pdf, TestContext.Current.CancellationToken);

        byte[] bytes = File.ReadAllBytes(_pdf);
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF"u8.ToArray(), bytes[..4]);
    }

    /// <summary>A page that frames a local file and calls a server prints without either.</summary>
    [Fact]
    public async Task APage_ReachesNeitherAFileNorAServer()
    {
        Assert.SkipUnless(PrintsWithABrowser, SkipReason);
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        string server = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
        string secret = Path.Combine(_folder, "secret.txt");
        File.WriteAllText(secret, "secret");
        File.WriteAllText(
            _html,
            $"<!DOCTYPE html><h1>Report</h1><iframe src=\"{new Uri(secret).AbsoluteUri}\"></iframe><img src=\"{server}/pixel.png\">"
            + $"<script>fetch('{server}/fetch').catch(() => {{}}); new Image().src = '{server}/image';</script>");

        await CreateConverter().ConvertAsync(_html, _pdf, TestContext.Current.CancellationToken);

        Assert.True(File.Exists(_pdf));
        Assert.False(listener.Pending());
    }
}
