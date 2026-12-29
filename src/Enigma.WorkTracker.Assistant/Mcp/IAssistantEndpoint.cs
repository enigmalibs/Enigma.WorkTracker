using System;

namespace Enigma.WorkTracker.Assistant.Mcp;

/// <summary>Where Claude Code reaches the in-process MCP server.</summary>
public interface IAssistantEndpoint
{
    /// <summary>The MCP endpoint; <see langword="null"/> until started, after a failed start and once stopped.</summary>
    Uri? Endpoint { get; }

    /// <summary>The <c>--mcp-config</c> file naming the endpoint and its token; <see langword="null"/> like <see cref="Endpoint"/>.</summary>
    string? McpConfigPath { get; }
}
