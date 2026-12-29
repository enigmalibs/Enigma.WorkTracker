using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Assistant.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Assistant;

/// <summary>Registers the assistant services.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the sign-in, the Claude Code client, the tool operations, the in-process MCP server (a
        /// hosted service) and the conversation. Needs the Core services (<c>AddWorkTrackerCore</c>) and logging.
        /// </summary>
        public IServiceCollection AddWorkTrackerAssistant()
        {
            services.AddSingleton<IAssistantSignInService, AssistantSignInService>();
            services.AddSingleton<IClaudeCliLocator, ClaudeCliLocator>();
            services.AddSingleton<IProcessRunner, SystemProcessRunner>();
            services.AddSingleton<IClaudeCliLauncher, ClaudeCliLauncher>();
            services.AddSingleton<IAssistantClient, ClaudeCliAssistantClient>();
            services.AddSingleton<IClaudeCliStatusService, ClaudeCliStatusService>();
            services.AddSingleton<IAssistantWorkspaceToolService, AssistantWorkspaceToolService>();
            services.AddSingleton<IAssistantToolService, AssistantToolService>();
            services.AddSingleton<IBrowserLocator, BrowserLocator>();
            services.AddSingleton<IHtmlToPdfConverter, HeadlessBrowserPdfConverter>();
            services.AddSingleton<IAssistantFileToolService, AssistantFileToolService>();
            services.AddSingleton<AssistantToolset>();
            services.AddSingleton<WorkTrackerMcpServer>();
            services.AddSingleton<IAssistantEndpoint>(provider => provider.GetRequiredService<WorkTrackerMcpServer>());
            services.AddHostedService(provider => provider.GetRequiredService<WorkTrackerMcpServer>());
            services.AddSingleton<IAssistantConversation, AssistantConversation>();
            return services;
        }
    }
}
