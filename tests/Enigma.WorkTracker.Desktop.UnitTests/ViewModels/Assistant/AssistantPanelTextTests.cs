using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Assistant;

public sealed class AssistantPanelTextTests
{
    [Theory]
    [InlineData(true, true, AssistantPanelViewModel.ApiKeyLimitReachedNotice)]
    [InlineData(true, false, AssistantPanelViewModel.ApiKeyLimitCloseNotice)]
    [InlineData(false, true, AssistantPanelViewModel.SubscriptionLimitReachedNotice)]
    [InlineData(false, false, AssistantPanelViewModel.SubscriptionLimitCloseNotice)]
    public void LimitNotice_NamesTheAccount(bool usedApiKey, bool reached, string expected)
        => Assert.Equal(expected, AssistantPanelViewModel.LimitNotice(usedApiKey, reached));

    [Theory]
    [InlineData(AssistantAuthentication.Subscription, null, AssistantPanelViewModel.SubscriptionStatus)]
    [InlineData(AssistantAuthentication.Subscription, "plain:key", AssistantPanelViewModel.SubscriptionStatus)]
    [InlineData(AssistantAuthentication.ApiKey, "plain:key", AssistantPanelViewModel.ApiKeyStatus)]
    [InlineData(AssistantAuthentication.ApiKey, null, AssistantPanelViewModel.NoApiKeyStatus)]
    [InlineData(AssistantAuthentication.ApiKey, " ", AssistantPanelViewModel.NoApiKeyStatus)]
    public void DescribeSignIn_SaysWhatTheNextMessageUses(AssistantAuthentication authentication, string? apiKey, string expected)
        => Assert.Equal(expected, AssistantPanelViewModel.DescribeSignIn(new AssistantSettings { Authentication = authentication, ApiKey = apiKey }));

    [Theory]
    [InlineData(true, 0.5, "opus · API key")]
    [InlineData(false, 0.424, "opus · 5-hour limit: 42 % used")]
    [InlineData(false, 0.0, "opus · 5-hour limit: 0 % used")]
    [InlineData(false, null, "opus")]
    public void DescribeLastTurn_ShowsTheWindow_OfTheSubscriptionOnly(bool usedApiKey, double? utilization, string expected)
        => Assert.Equal(expected, AssistantPanelViewModel.DescribeLastTurn("opus", usedApiKey, utilization));
}
