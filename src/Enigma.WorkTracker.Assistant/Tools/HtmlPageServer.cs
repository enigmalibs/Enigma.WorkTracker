using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.Unicode;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// Serves one HTML file to the browser that prints it, on <c>127.0.0.1</c> and a random port, for the time of
/// one conversion. The page comes from an <c>http</c> origin, so it cannot load <c>file:</c> resources, and the
/// browser uses this server as its proxy: whatever else the page asks for, on any host, is refused here.
/// </summary>
/// <remarks>
/// Under a one-time path it answers with the page and with the style sheets, scripts, images and fonts found in
/// the page's folder. Data files are never served: the page may sit beside <c>settings.json</c>.
/// </remarks>
internal sealed class HtmlPageServer : IAsyncDisposable
{
    // No frame, form, plug-in, connection or WebRTC; script and style may be inline, as a self-contained page has them.
    internal const string ContentSecurityPolicy =
        "default-src 'none'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; font-src 'self' data:; "
        + "script-src 'self' 'unsafe-inline'; base-uri 'none'; form-action 'none'; webrtc 'block'";

    // What a page may load from its own folder. An extension that is not listed is refused.
    private static readonly IReadOnlyDictionary<string, string> AssetTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".css"] = "text/css",
        [".js"] = "text/javascript",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".otf"] = "font/otf",
    };

    private readonly string _htmlPath;
    private readonly string _folder;
    private readonly string _prefix = "/" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16)) + "/";
    private readonly WebApplication _app;
    private byte[] _html = [];
    private string? _authority;

    public HtmlPageServer(string htmlPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(htmlPath);

        _htmlPath = Path.GetFullPath(htmlPath);
        _folder = Path.GetDirectoryName(_htmlPath) ?? throw new ArgumentException("The HTML path has no folder.", nameof(htmlPath));

        // The empty builder reads no configuration: nothing in the environment can add an address or a log.
        WebApplicationBuilder builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore().ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Listen(IPAddress.Loopback, 0);
        });
        _app = builder.Build();
        _app.Run(RespondAsync);
    }

    /// <summary>Reads the page, starts listening and returns the page's one-time address.</summary>
    public async Task<Uri> StartAsync(CancellationToken cancellationToken = default)
    {
        _html = await File.ReadAllBytesAsync(_htmlPath, cancellationToken).ConfigureAwait(false);
        await _app.StartAsync(cancellationToken).ConfigureAwait(false);
        string authority = new Uri(_app.Urls.First()).Authority;
        _authority = authority;
        return new Uri($"http://{authority}{_prefix}{Uri.EscapeDataString(Path.GetFileName(_htmlPath))}");
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private async Task RespondAsync(HttpContext context)
    {
        HttpResponse response = context.Response;
        if (!TryGetName(context.Request, out string? name))
        {
            response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        bool withBody = HttpMethods.IsGet(context.Request.Method);
        if (string.Equals(name, Path.GetFileName(_htmlPath), StringComparison.Ordinal))
        {
            // Over HTTP a browser does not guess UTF-8 as it does for a local file, so say it; for any other
            // encoding the page's own declaration counts.
            WriteHeaders(response, Utf8.IsValid(_html) ? "text/html; charset=utf-8" : "text/html");
            if (withBody)
            {
                await response.Body.WriteAsync(_html, context.RequestAborted).ConfigureAwait(false);
            }
        }
        else if (AssetTypes.TryGetValue(Path.GetExtension(name), out string? contentType) && FindAsset(name) is { } asset)
        {
            WriteHeaders(response, contentType);
            if (withBody)
            {
                await response.SendFileAsync(asset, context.RequestAborted).ConfigureAwait(false);
            }
        }
        else
        {
            response.StatusCode = StatusCodes.Status403Forbidden;
        }
    }

    private static void WriteHeaders(HttpResponse response, string contentType)
    {
        response.ContentType = contentType;
        response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
        response.Headers.XContentTypeOptions = "nosniff";
        response.Headers.CacheControl = "no-store";
    }

    /// <summary>
    /// The file name asked for under the one-time path. As the browser's proxy the server also receives the
    /// requests meant for other hosts: those have none.
    /// </summary>
    private bool TryGetName(HttpRequest request, [NotNullWhen(true)] out string? name)
    {
        name = null;
        if ((!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
            || !string.Equals(request.Host.Value, _authority, StringComparison.OrdinalIgnoreCase)
            || request.Path.Value is not { } path
            || !path.StartsWith(_prefix, StringComparison.Ordinal))
        {
            return false;
        }

        name = path[_prefix.Length..];
        return true;
    }

    /// <summary>The asset's full path when it is a plain file under the page's folder, reached without any link.</summary>
    private string? FindAsset(string name)
    {
        if (name.Contains('\\', StringComparison.Ordinal) || name.Contains(':', StringComparison.Ordinal) || name.Contains('\0', StringComparison.Ordinal))
        {
            return null;
        }

        string current = _folder;
        foreach (string segment in name.Split('/'))
        {
            if (segment is "" or "." or "..")
            {
                return null;
            }

            current = Path.Combine(current, segment);
            if (new FileInfo(current).LinkTarget is not null)
            {
                return null;
            }
        }

        return File.Exists(current) ? current : null;
    }
}
