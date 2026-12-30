using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class AssistantSummaryTests
{
    private static ClaudeCliStatus Status(
        bool isInstalled = true,
        AssistantAuthentication authentication = AssistantAuthentication.Subscription,
        bool isLoggedIn = false,
        string? authMethod = null,
        string? subscriptionType = null,
        string? signInProblem = null,
        string? problem = null)
        => new(isInstalled, "/usr/bin/claude", "2.0.0", authentication, isLoggedIn, authMethod, subscriptionType, signInProblem, problem);

    [Fact]
    public void NotInstalled() => Assert.Equal(AssistantSettingsViewModel.NotInstalledText, AssistantSettingsViewModel.Summarize(Status(isInstalled: false)));

    [Fact]
    public void ReadyWithAnApiKey()
        => Assert.Equal(
            AssistantSettingsViewModel.ApiKeyReadyText,
            AssistantSettingsViewModel.Summarize(Status(authentication: AssistantAuthentication.ApiKey, isLoggedIn: true, authMethod: ClaudeCliStatus.ApiKeyAuthMethod)));

    [Theory]
    [InlineData("max", "Signed in with your Claude subscription (max).")]
    [InlineData("", "Signed in with your Claude subscription.")]
    [InlineData(null, "Signed in with your Claude subscription.")]
    public void ReadyWithASubscription(string? type, string expected)
        => Assert.Equal(
            expected,
            AssistantSettingsViewModel.Summarize(Status(isLoggedIn: true, authMethod: ClaudeCliStatus.SubscriptionAuthMethod, subscriptionType: type)));

    [Fact]
    public void WhatTheSignInLacks_ComesFirst()
        => Assert.Equal(
            "No key is saved.",
            AssistantSettingsViewModel.Summarize(Status(authentication: AssistantAuthentication.ApiKey, signInProblem: "No key is saved.", problem: "other")));

    [Fact]
    public void AnotherLogin()
        => Assert.Equal(AssistantSettingsViewModel.OtherLoginText, AssistantSettingsViewModel.Summarize(Status(isLoggedIn: true, authMethod: "console")));

    [Fact]
    public void SignedOut() => Assert.Equal(AssistantSettingsViewModel.SignedOutText, AssistantSettingsViewModel.Summarize(Status()));

    [Fact]
    public void AnUnreadableState()
        => Assert.Equal("The state of Claude Code could not be read.", AssistantSettingsViewModel.Summarize(Status(problem: "timed out")));
}
