using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class AssistantTextTests
{
    [Theory]
    [InlineData(true, true, AssistantText.ApiKeyLimitReachedNotice)]
    [InlineData(true, false, AssistantText.ApiKeyLimitCloseNotice)]
    [InlineData(false, true, AssistantText.SubscriptionLimitReachedNotice)]
    [InlineData(false, false, AssistantText.SubscriptionLimitCloseNotice)]
    public void LimitNotice_NamesTheAccount(bool usedApiKey, bool reached, string expected)
        => Assert.Equal(expected, AssistantText.LimitNotice(usedApiKey, reached));

    [Theory]
    [InlineData(AssistantAuthentication.Subscription, null, AssistantText.SubscriptionStatus)]
    [InlineData(AssistantAuthentication.Subscription, "plain:key", AssistantText.SubscriptionStatus)]
    [InlineData(AssistantAuthentication.ApiKey, "plain:key", AssistantText.ApiKeyStatus)]
    [InlineData(AssistantAuthentication.ApiKey, null, AssistantText.NoApiKeyStatus)]
    [InlineData(AssistantAuthentication.ApiKey, " ", AssistantText.NoApiKeyStatus)]
    public void DescribeSignIn_SaysWhatTheNextMessageUses(AssistantAuthentication authentication, string? apiKey, string expected)
        => Assert.Equal(expected, AssistantText.DescribeSignIn(new AssistantSettings { Authentication = authentication, ApiKey = apiKey }));

    [Theory]
    [InlineData(true, 0.5, "opus · API key")]
    [InlineData(false, 0.424, "opus · 5-hour limit: 42 % used")]
    [InlineData(false, 0.0, "opus · 5-hour limit: 0 % used")]
    [InlineData(false, null, "opus")]
    public void DescribeLastTurn_ShowsTheWindow_OfTheSubscriptionOnly(bool usedApiKey, double? utilization, string expected)
        => Assert.Equal(expected, AssistantText.DescribeLastTurn("opus", usedApiKey, utilization));
}
