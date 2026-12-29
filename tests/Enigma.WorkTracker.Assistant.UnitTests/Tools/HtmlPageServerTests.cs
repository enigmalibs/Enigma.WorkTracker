using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

/// <summary>Everything the printed page may reach goes through this server, so what it refuses is the point.</summary>
public sealed class HtmlPageServerTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "worktracker-page-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _folder;
    private readonly HttpClient _client = new();
    private readonly HtmlPageServer _server;
    private Uri _page = new("http://127.0.0.1/");

    public HtmlPageServerTests()
    {
        _folder = Path.Combine(_root, "files");
        Directory.CreateDirectory(Path.Combine(_folder, "img"));
        File.WriteAllText(Path.Combine(_root, "secret.css"), "outside");
        File.WriteAllText(Path.Combine(_folder, "my report.html"), "<h1>Résumé</h1>");
        File.WriteAllText(Path.Combine(_folder, "other.html"), "other page");
        File.WriteAllText(Path.Combine(_folder, "settings.json"), "{}");
        File.WriteAllText(Path.Combine(_folder, "style.css"), "h1 { color: red }");
        File.WriteAllText(Path.Combine(_folder, "img", "logo.svg"), "<svg/>");
        _server = new HtmlPageServer(Path.Combine(_folder, "my report.html"));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _page = await _server.StartAsync(Ct);

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _server.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    private Uri Beside(string relative) => new(_page.AbsoluteUri[..(_page.AbsoluteUri.LastIndexOf('/') + 1)] + relative);

    [Fact]
    public async Task ThePage_IsServedOnLoopback_WithItsPolicy()
    {
        using HttpResponseMessage response = await _client.GetAsync(_page, Ct);

        Assert.Equal("http", _page.Scheme);
        Assert.Equal("127.0.0.1", _page.Host);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.Equal(HtmlPageServer.ContentSecurityPolicy, Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("<h1>Résumé</h1>", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task APageThatIsNotUtf8_KeepsItsOwnDeclaration()
    {
        string html = Path.Combine(_folder, "latin.html");
        File.WriteAllBytes(html, Encoding.Latin1.GetBytes("<meta charset=\"iso-8859-1\">é"));
        await using HtmlPageServer server = new(html);

        using HttpResponseMessage response = await _client.GetAsync(await server.StartAsync(Ct), Ct);

        Assert.Equal("text/html", response.Content.Headers.ContentType?.ToString());
    }

    [Theory]
    [InlineData("style.css", "text/css")]
    [InlineData("img/logo.svg", "image/svg+xml")]
    public async Task AnAssetBesideThePage_IsServed(string name, string contentType)
    {
        using HttpResponseMessage response = await _client.GetAsync(Beside(name), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.ToString());
    }

    [Theory]
    [InlineData("settings.json")]
    [InlineData("other.html")]
    [InlineData("missing.css")]
    [InlineData("img")]
    [InlineData("")]
    [InlineData("..%2Fsecret.css")]
    [InlineData("..%5Csecret.css")]
    [InlineData("img%2F..%2F..%2Fsecret.css")]
    [InlineData("img//logo.svg")]
    public async Task AnythingElse_IsRefused(string name)
        => Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(Beside(name).PathAndQuery));

    [Fact]
    public async Task AnAbsolutePath_IsRefused()
        => Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(Beside(Uri.EscapeDataString(Path.Combine(_root, "secret.css"))).PathAndQuery));

    [Fact]
    public async Task ALink_IsRefused_EvenToAnAllowedType()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating a symbolic link needs a privilege on Windows.");
        File.CreateSymbolicLink(Path.Combine(_folder, "link.css"), Path.Combine(_root, "secret.css"));
        Directory.CreateSymbolicLink(Path.Combine(_folder, "up"), _root);

        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(Beside("link.css").PathAndQuery));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(Beside("up/secret.css").PathAndQuery));
    }

    [Fact]
    public async Task WithoutTheOneTimePath_IsRefused()
    {
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync("/my%20report.html"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync("/AAAAAAAAAAAAAAAAAAAAAA/my%20report.html"));
    }

    [Fact]
    public async Task APost_IsRefused()
    {
        using HttpResponseMessage response = await _client.PostAsync(_page, new StringContent("data"), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>What the browser sends to its proxy: the whole address for http, CONNECT for https.</summary>
    [Fact]
    public async Task AsAProxy_ItServesThePage_AndRefusesEveryOtherHost()
    {
        string path = _page.PathAndQuery;

        Assert.Equal(HttpStatusCode.OK, await RequestAsync($"GET {_page.AbsoluteUri} HTTP/1.1", _page.Authority));
        Assert.Equal(HttpStatusCode.Forbidden, await RequestAsync($"GET http://example.com{path} HTTP/1.1", "example.com"));
        Assert.Equal(HttpStatusCode.Forbidden, await RequestAsync($"GET http://127.0.0.1:1{path} HTTP/1.1", "127.0.0.1:1"));
        Assert.Equal(HttpStatusCode.Forbidden, await RequestAsync($"GET http://localhost:{_page.Port}{path} HTTP/1.1", $"localhost:{_page.Port}"));
        Assert.Equal(HttpStatusCode.Forbidden, await RequestAsync("CONNECT example.com:443 HTTP/1.1", "example.com:443"));
    }

    [Fact]
    public async Task OnceDisposed_ItNoLongerAnswers()
    {
        HtmlPageServer server = new(Path.Combine(_folder, "other.html"));
        Uri page = await server.StartAsync(Ct);
        await server.DisposeAsync();

        await Assert.ThrowsAsync<HttpRequestException>(() => _client.GetAsync(page, Ct));
    }

    private Task<HttpStatusCode> StatusOfAsync(string path) => RequestAsync($"GET {path} HTTP/1.1", _page.Authority);

    /// <summary>Sends the request line as it is: <see cref="HttpClient"/> would tidy the path first.</summary>
    private async Task<HttpStatusCode> RequestAsync(string requestLine, string host)
    {
        using TcpClient tcp = new();
        await tcp.ConnectAsync(IPAddress.Loopback, _page.Port, Ct);
        await using NetworkStream stream = tcp.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"{requestLine}\r\nHost: {host}\r\nConnection: close\r\n\r\n"), Ct);
        using StreamReader reader = new(stream);
        string status = await reader.ReadLineAsync(Ct) ?? string.Empty;
        return (HttpStatusCode)int.Parse(status.Split(' ').ElementAt(1), System.Globalization.CultureInfo.InvariantCulture);
    }
}
