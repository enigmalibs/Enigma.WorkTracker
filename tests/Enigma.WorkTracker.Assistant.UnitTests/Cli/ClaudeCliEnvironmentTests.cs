using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Cli;

public sealed class ClaudeCliEnvironmentTests
{
    [Fact]
    public void TheSixAccountVariables_AreAlwaysRemoved()
    {
        Assert.Equal(
            ["ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY"],
            ClaudeCliEnvironment.RemovedVariables);
    }

    [Fact]
    public void AnApiKeySignIn_SetsTheKey_AndNothingElse()
    {
        Assert.Equal(
            [new("ANTHROPIC_API_KEY", "sk-ant-test")],
            ClaudeCliEnvironment.SetVariables(StubSignInService.WithKey("sk-ant-test")));
    }

    [Fact]
    public void TheSubscription_SetsNothing()
    {
        Assert.Empty(ClaudeCliEnvironment.SetVariables(StubSignInService.Subscription));
    }

    [Fact]
    public void AnApiKeySignIn_WithoutAKey_SetsNothing()
    {
        Assert.Empty(ClaudeCliEnvironment.SetVariables(StubSignInService.WithoutKey));
        Assert.Empty(ClaudeCliEnvironment.SetVariables(new AssistantSignIn(AssistantAuthentication.ApiKey, string.Empty, null)));
    }

    [Fact]
    public void TheSubscription_NeverPassesAKey_EvenIfOneIsGiven()
    {
        Assert.Empty(ClaudeCliEnvironment.SetVariables(new AssistantSignIn(AssistantAuthentication.Subscription, "sk-ant-test", null)));
    }
}
