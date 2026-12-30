using System;
using System.Globalization;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>The words of the assistant panel: its notices, its status line and the hint of its message box.</summary>
internal static class AssistantText
{
    internal const string NoDataNotice = $"The assistant cannot reach your {ProductInformation.DisplayName} data right now; it can only chat.";
    internal const string SubscriptionLimitReachedNotice = "Your Claude subscription's usage limit is reached. The assistant can answer again once it resets.";
    internal const string SubscriptionLimitCloseNotice = "Your Claude subscription's usage limit is close.";
    internal const string ApiKeyLimitReachedNotice = "Your API key's rate limit is reached. The assistant can answer again once it resets.";
    internal const string ApiKeyLimitCloseNotice = "Your API key's rate limit is close.";
    internal const string StoppedNotice = "Stopped.";
    internal const string UnfinishedAnswer = "The assistant could not finish this answer.";
    internal const string DefaultPlaceholder = "Ask about your projects, tasks and follow-ups…";
    internal const string AnswerPlaceholder = "Click an option above, or type your own answer…";
    internal const string SubscriptionStatus = "Uses your Claude subscription.";
    internal const string ApiKeyStatus = "Uses your Anthropic API key.";
    internal const string NoApiKeyStatus = "Add your Anthropic API key in Settings to use the assistant.";

    internal static string LimitNotice(bool usedApiKey, bool reached) => (usedApiKey, reached) switch
    {
        (true, true) => ApiKeyLimitReachedNotice,
        (true, false) => ApiKeyLimitCloseNotice,
        (false, true) => SubscriptionLimitReachedNotice,
        (false, false) => SubscriptionLimitCloseNotice,
    };

    /// <summary>The account the next message is billed to, as saved in Settings.</summary>
    internal static string DescribeSignIn(AssistantSettings settings) => settings.Authentication switch
    {
        AssistantAuthentication.Subscription => SubscriptionStatus,
        _ => string.IsNullOrWhiteSpace(settings.ApiKey) ? NoApiKeyStatus : ApiKeyStatus,
    };

    /// <summary>The model and the account of the last answer; the 5-hour window is the subscription's.</summary>
    internal static string DescribeLastTurn(string model, bool usedApiKey, double? fiveHourUtilization)
    {
        if (usedApiKey)
        {
            return $"{model} · API key";
        }

        return fiveHourUtilization is { } used
            ? string.Create(CultureInfo.InvariantCulture, $"{model} · 5-hour limit: {Math.Round(used * 100):0} % used")
            : model;
    }
}
