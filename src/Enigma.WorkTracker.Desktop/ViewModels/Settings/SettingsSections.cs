namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// The section ViewModels of the Settings page, resolved together so the page's constructor stays within
/// the house limit of four dependencies.
/// </summary>
public sealed record SettingsSections(
    AppearanceSettingsViewModel Appearance,
    StorageSettingsViewModel Storage,
    ReminderSettingsViewModel Reminders,
    AssistantSettingsViewModel Assistant,
    AssistantSignInSettingsViewModel SignIn,
    AssistantFileAccessSettingsViewModel FileAccess);
