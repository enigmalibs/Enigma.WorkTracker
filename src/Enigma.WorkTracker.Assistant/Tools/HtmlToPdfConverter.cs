using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>Turns an HTML file into a PDF file.</summary>
public interface IHtmlToPdfConverter
{
    /// <summary>
    /// Prints <paramref name="htmlPath"/> to <paramref name="pdfPath"/>, replacing it. Both are full paths and
    /// the PDF's folder exists. A problem to tell the user is an <see cref="AssistantToolException"/>.
    /// </summary>
    Task ConvertAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Prints with a headless Edge or Chrome (<c>--print-to-pdf</c>) in a throw-away profile, into a temporary file
/// that replaces the PDF only once it is complete.
/// </summary>
/// <remarks>
/// The HTML may hold text that anyone wrote, so the browser gets it from a <see cref="HtmlPageServer"/> and
/// reaches nothing else: no local file beyond the page's own assets, and no network.
/// </remarks>
public sealed partial class HeadlessBrowserPdfConverter : IHtmlToPdfConverter
{
    internal const string NoBrowserMessage = "No Microsoft Edge or Google Chrome was found to make the PDF. Tell the user; the HTML file is still there.";
    internal const string TimeoutMessage = "Making the PDF took longer than 60 seconds and was stopped. Try a smaller document.";
    internal const string NoOutputMessage = "The browser did not produce the PDF. Check that the HTML file opens in a browser.";

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    private readonly IBrowserLocator _locator;
    private readonly IProcessRunner _runner;
    private readonly ILogger<HeadlessBrowserPdfConverter> _logger;
    private readonly TimeSpan _timeout;

    public HeadlessBrowserPdfConverter(IBrowserLocator locator, IProcessRunner runner, ILogger<HeadlessBrowserPdfConverter> logger)
        : this(locator, runner, logger, DefaultTimeout)
    {
    }

    internal HeadlessBrowserPdfConverter(IBrowserLocator locator, IProcessRunner runner, ILogger<HeadlessBrowserPdfConverter> logger, TimeSpan timeout)
    {
        _locator = locator;
        _runner = runner;
        _logger = logger;
        _timeout = timeout;
    }

    public async Task ConvertAsync(string htmlPath, string pdfPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(htmlPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(pdfPath);

        string browser = _locator.Locate() ?? throw new AssistantToolException(NoBrowserMessage);
        string profile = Path.Combine(Path.GetTempPath(), "worktracker-pdf-" + Guid.NewGuid().ToString("N"));
        string partial = Path.Combine(
            Path.GetDirectoryName(pdfPath) ?? throw new ArgumentException("The PDF path has no folder.", nameof(pdfPath)),
            "." + Path.GetFileNameWithoutExtension(pdfPath) + "." + Guid.NewGuid().ToString("N")[..8] + ".partial.pdf");
        Directory.CreateDirectory(profile);
        try
        {
            HtmlPageServer server = new(htmlPath);
            await using (server.ConfigureAwait(false))
            {
                Uri page = await server.StartAsync(cancellationToken).ConfigureAwait(false);
                ProcessSpec spec = new(browser, BuildArguments(page, partial, profile), profile, [], StandardInput: null);
                await RunAsync(spec, cancellationToken).ConfigureAwait(false);
            }

            FileInfo output = new(partial);
            if (!output.Exists || output.Length == 0)
            {
                throw new AssistantToolException(NoOutputMessage);
            }

            File.Move(partial, pdfPath, overwrite: true);
            LogConverted(pdfPath, output.Length);
        }
        finally
        {
            TryDelete(() => File.Delete(partial));
            TryDelete(() => Directory.Delete(profile, recursive: true));
        }
    }

    /// <summary>
    /// The page's own server is also the browser's proxy, loopback addresses included (<c>&lt;-loopback&gt;</c>), so
    /// every request ends there. Name resolution and WebRTC, which do not go through a proxy, are turned off.
    /// </summary>
    internal static IReadOnlyList<string> BuildArguments(Uri page, string pdfPath, string profile) =>
    [
        "--headless",
        "--disable-gpu",
        "--no-first-run",
        "--no-default-browser-check",
        "--disable-extensions",
        "--no-pdf-header-footer",
        "--proxy-server=" + page.Authority,
        "--proxy-bypass-list=<-loopback>",
        "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE " + page.Host,
        "--force-webrtc-ip-handling-policy=disable_non_proxied_udp",
        "--user-data-dir=" + profile,
        "--print-to-pdf=" + pdfPath,
        page.AbsoluteUri,
    ];

    private async Task RunAsync(ProcessSpec spec, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        IRunningProcess process = _runner.Start(spec);
        try
        {
            // Drain stdout so a chatty browser can never block on a full pipe.
            await foreach (string _ in process.ReadLinesAsync(timeout.Token).ConfigureAwait(false))
            {
            }

            int exitCode = await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            if (exitCode != 0)
            {
                LogBrowserExit(exitCode, Excerpt(await process.ReadErrorAsync(timeout.Token).ConfigureAwait(false)));
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogTimedOut(_timeout.TotalSeconds);
            throw new AssistantToolException(TimeoutMessage);
        }
        finally
        {
            process.Kill();
            await process.DisposeAsync().ConfigureAwait(false);
        }
    }

    private void TryDelete(Action delete)
    {
        try
        {
            delete();
        }
        catch (IOException exception)
        {
            LogCleanupFailed(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogCleanupFailed(exception);
        }
    }

    private static string Excerpt(string text)
    {
        string trimmed = text.Trim();
        return trimmed.Length <= 500 ? trimmed : trimmed[..500];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The assistant saved a PDF: {Path} ({Bytes} bytes).")]
    private partial void LogConverted(string path, long bytes);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The browser exited with code {ExitCode} while making a PDF: {Error}")]
    private partial void LogBrowserExit(int exitCode, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Making a PDF was stopped after {Seconds} s.")]
    private partial void LogTimedOut(double seconds);

    [LoggerMessage(Level = LogLevel.Debug, Message = "A temporary file of the PDF conversion could not be deleted.")]
    private partial void LogCleanupFailed(Exception exception);
}
