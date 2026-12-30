using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class AssistantSignInSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new();
    private readonly RecordingFeedback _feedback = new();

    private AssistantSignInSettingsViewModel Open() => new(new AssistantSignInService(_settings, new PlainSecretProtector()), _feedback);

    [Fact]
    public void AFirstUse_AsksForAKey()
    {
        AssistantSignInSettingsViewModel section = Open();

        Assert.True(section.IsApiKey);
        Assert.Equal(AssistantSignInSettingsViewModel.NoKeyText, section.KeyStateText);
        Assert.True(section.ShowsUnencryptedWarning);
        Assert.False(section.SaveKeyCommand.CanExecute(null));
        Assert.False(section.RemoveKeyCommand.CanExecute(null));
    }

    [Fact]
    public async Task ASavedKey_LeavesTheBox_AndCanBeRemoved()
    {
        AssistantSignInSettingsViewModel section = Open();
        section.ApiKey = "sk-ant-test";
        Assert.True(section.SaveKeyCommand.CanExecute(null));

        await section.SaveKeyCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, section.ApiKey);
        Assert.Equal(AssistantSignInSettingsViewModel.KeySavedText, section.KeyStateText);
        Assert.True(section.RemoveKeyCommand.CanExecute(null));
        Assert.NotNull(_settings.Current.Assistant.ApiKey);
        Assert.Equal("Success", Assert.Single(_feedback.Shown).Kind);
    }

    [Fact]
    public async Task ARefusedKey_IsAWarning_AndStaysInTheBox()
    {
        AssistantSignInSettingsViewModel section = Open();
        section.ApiKey = "two words";

        await section.SaveKeyCommand.ExecuteAsync(null);

        Assert.Equal("Warning", Assert.Single(_feedback.Shown).Kind);
        Assert.Equal("two words", section.ApiKey);
        Assert.Null(_settings.Current.Assistant.ApiKey);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemovingTheKey_AsksFirst(bool confirms)
    {
        AssistantSignInSettingsViewModel section = Open();
        section.ApiKey = "sk-ant-test";
        await section.SaveKeyCommand.ExecuteAsync(null);
        _feedback.Confirms = confirms;

        await section.RemoveKeyCommand.ExecuteAsync(null);

        Assert.Equal([AssistantSignInSettingsViewModel.RemoveTitle], _feedback.Confirmations);
        Assert.Equal(!confirms, section.HasKey);
        Assert.Equal(!confirms, _settings.Current.Assistant.ApiKey is not null);
    }

    [Fact]
    public async Task TheSubscription_IsSaved_AndPointsToAnUnusedKey()
    {
        AssistantSignInSettingsViewModel section = Open();
        section.ApiKey = "sk-ant-test";
        await section.SaveKeyCommand.ExecuteAsync(null);

        section.SelectedOption = section.Options.Single(option => option.Value == AssistantAuthentication.Subscription);

        Assert.Equal(AssistantAuthentication.Subscription, _settings.Current.Assistant.Authentication);
        Assert.Equal(AssistantSignInSettingsViewModel.SubscriptionDescription, section.Description);
        Assert.True(section.ShowsUnusedKeyNote);
    }

    [Fact]
    public async Task AFailedSave_IsShown_AndKeepsTheKeyInTheBox()
    {
        AssistantSignInSettingsViewModel section = Open();
        section.ApiKey = "sk-ant-test";
        _settings.SaveFailure = new IOException("disk full");

        await section.SaveKeyCommand.ExecuteAsync(null);

        Assert.Equal([_settings.SaveFailure], _feedback.Exceptions);
        Assert.Equal("sk-ant-test", section.ApiKey);
    }
}
