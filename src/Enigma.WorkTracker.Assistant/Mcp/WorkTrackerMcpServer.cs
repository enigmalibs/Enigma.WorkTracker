using System;
using System.Buffers.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.AspNetCore;

namespace Enigma.WorkTracker.Assistant.Mcp;

/// <summary>Where Claude Code reaches the in-process MCP server.</summary>
public interface IAssistantEndpoint
{
    /// <summary>The MCP endpoint; <see langword="null"/> until started, after a failed start and once stopped.</summary>
    Uri? Endpoint { get; }

    /// <summary>The <c>--mcp-config</c> file naming the endpoint and its token; <see langword="null"/> like <see cref="Endpoint"/>.</summary>
    string? McpConfigPath { get; }
}

/// <summary>
/// Serves <see cref="WorkTrackerMcpTools"/> over Streamable HTTP (stateless) on <c>127.0.0.1</c> and a random
/// port, behind a bearer token that is new at every start and a <c>Host</c> check against DNS rebinding.
/// It never stops the application: a start that fails leaves the assistant without tools.
/// </summary>
public sealed partial class WorkTrackerMcpServer : IHostedService, IAssistantEndpoint, IAsyncDisposable
{
    /// <summary>The file name of the MCP configuration, in the assistant directory.</summary>
    public const string ConfigFileName = "mcp-config.json";

    private const string McpPath = "/mcp";

    private readonly AssistantToolset _toolset;
    private readonly IAppPaths _paths;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<WorkTrackerMcpServer> _logger;
    private WebApplication? _app;

    public WorkTrackerMcpServer(AssistantToolset toolset, IAppPaths paths, ILoggerFactory loggerFactory)
    {
        _toolset = toolset;
        _paths = paths;
        _loggerFactory = loggerFactory;
        _logger = loggerFactory.CreateLogger<WorkTrackerMcpServer>();
    }

    public Uri? Endpoint { get; private set; }

    public string? McpConfigPath { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        WebApplication? app = null;
        try
        {
            string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
            byte[] expectedAuthorization = Encoding.UTF8.GetBytes("Bearer " + token);

            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
            builder.Logging.ClearProviders();
            builder.Logging.AddProvider(new ForwardingLoggerProvider(_loggerFactory));
            builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
            builder.Logging.AddFilter("ModelContextProtocol", LogLevel.Warning);
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
            builder.Services.AddSingleton(_toolset);
            builder.Services.AddMcpServer()
                .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
                .WithTools<WorkTrackerMcpTools>();

            app = builder.Build();
            int port = 0;
            app.Use(async (context, next) =>
            {
                string host = context.Request.Host.Value ?? string.Empty;
                if (!host.Equals($"127.0.0.1:{port}", StringComparison.OrdinalIgnoreCase)
                    && !host.Equals($"localhost:{port}", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }

                byte[] authorization = Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString());
                if (!CryptographicOperations.FixedTimeEquals(authorization, expectedAuthorization))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                await next(context).ConfigureAwait(false);
            });
            app.MapMcp(McpPath);

            await app.StartAsync(cancellationToken).ConfigureAwait(false);
            port = new Uri(app.Urls.First()).Port;
            Uri endpoint = new($"http://127.0.0.1:{port}{McpPath}");

            // The file holds the token that opens the user's data: nobody else may read it, not even briefly.
            OwnerOnly.CreateDirectory(_paths.AssistantDirectory);
            string configPath = Path.Combine(_paths.AssistantDirectory, ConfigFileName);
            FileStream config = OwnerOnly.CreateFile(configPath);
            await using (config.ConfigureAwait(false))
            {
                await config.WriteAsync(BuildConfig(endpoint, token), cancellationToken).ConfigureAwait(false);
            }

            _app = app;
            Endpoint = endpoint;
            McpConfigPath = configPath;
            LogStarted(port);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogStartFailed(exception);
            if (app is not null)
            {
                await app.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        WebApplication? app = _app;
        string? configPath = McpConfigPath;
        _app = null;
        Endpoint = null;
        McpConfigPath = null;

        if (configPath is not null)
        {
            try
            {
                File.Delete(configPath);
            }
            catch (IOException exception)
            {
                LogConfigNotDeleted(exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogConfigNotDeleted(exception);
            }
        }

        if (app is not null)
        {
            // Off the caller's synchronization context: the desktop app stops its host by blocking the UI
            // thread, and the web application's shutdown would otherwise wait for that thread.
            await Task.Run(
                async () =>
                {
                    await app.StopAsync(cancellationToken).ConfigureAwait(false);
                    await app.DisposeAsync().ConfigureAwait(false);
                },
                CancellationToken.None).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync(CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>The shape Claude Code reads with <c>--mcp-config</c>.</summary>
    private static byte[] BuildConfig(Uri endpoint, string token)
    {
        using MemoryStream buffer = new();
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteStartObject("mcpServers");
            json.WriteStartObject(ClaudeCliArguments.McpServerName);
            json.WriteString("type", "http");
            json.WriteString("url", endpoint.AbsoluteUri);
            json.WriteStartObject("headers");
            json.WriteString("Authorization", "Bearer " + token);
            json.WriteEndObject();
            json.WriteEndObject();
            json.WriteEndObject();
            json.WriteEndObject();
        }

        return buffer.ToArray();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant MCP server listening on 127.0.0.1:{Port}.")]
    private partial void LogStarted(int port);

    [LoggerMessage(Level = LogLevel.Error, Message = "The assistant MCP server could not start; the assistant will run without access to the data.")]
    private partial void LogStartFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The assistant MCP configuration file could not be deleted.")]
    private partial void LogConfigNotDeleted(Exception exception);

    /// <summary>Hands the web application's loggers to the application's own logger factory.</summary>
    private sealed class ForwardingLoggerProvider(ILoggerFactory factory) : ILoggerProvider
    {
        public ILogger CreateLogger(string loggerName) => factory.CreateLogger(loggerName);

        public void Dispose()
        {
            // The factory belongs to the application.
        }
    }
}
