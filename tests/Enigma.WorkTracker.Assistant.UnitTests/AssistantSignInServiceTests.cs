using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests;

public sealed class AssistantSignInServiceTests
{
    private const string Key = "sk-ant-api03-test-key";

    private readonly FakeAppSettingsStore _settings = new();
    private int _saves;

    public AssistantSignInServiceTests()
    {
        _settings.Changed += (_, _) => _saves++;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AssistantSignInService Create(ISecretProtector? protector = null) => new(_settings, protector ?? new PlainSecretProtector());

    [Fact]
    public void AFirstUse_IsTheApiKey_WithoutAKey()
    {
        AssistantSignInService service = Create();

        Assert.Equal(AssistantAuthentication.ApiKey, service.Authentication);
        Assert.False(service.HasApiKey);
        Assert.Equal(new AssistantSignIn(AssistantAuthentication.ApiKey, null, AssistantSignInService.NoApiKeyMessage), service.GetCurrent());
    }

    [Fact]
    public async Task ASavedKey_IsStoredProtected_AndReadBackInClear()
    {
        AssistantSignInService service = Create();

        await service.SaveApiKeyAsync(Key, Ct);

        Assert.Equal("plain:" + Key, _settings.Current.Assistant.ApiKey);
        Assert.True(service.HasApiKey);
        Assert.Equal(new AssistantSignIn(AssistantAuthentication.ApiKey, Key, null), service.GetCurrent());
        Assert.Equal(1, _saves);
    }

    [Fact]
    public async Task SavingAKey_KeepsTheOtherAssistantSettings()
    {
        await _settings.SaveAsync(new AppSettings { Theme = AppTheme.Dark, Assistant = new AssistantSettings { Model = "haiku", FileAccess = AssistantFileAccess.AppDirectory } }, Ct);

        await Create().SaveApiKeyAsync(Key, Ct);

        Assert.Equal(AppTheme.Dark, _settings.Current.Theme);
        Assert.Equal(new AssistantSettings { Model = "haiku", FileAccess = AssistantFileAccess.AppDirectory, ApiKey = "plain:" + Key }, _settings.Current.Assistant);
    }

    [Fact]
    public async Task TheKey_IsTrimmed()
    {
        AssistantSignInService service = Create();

        await service.SaveApiKeyAsync("  " + Key + " \r\n", Ct);

        Assert.Equal(Key, service.GetCurrent().ApiKey);
    }

    [Theory]
    [InlineData("", AssistantSignInService.EmptyApiKeyMessage)]
    [InlineData("   ", AssistantSignInService.EmptyApiKeyMessage)]
    [InlineData("sk-ant api03", AssistantSignInService.MalformedApiKeyMessage)]
    [InlineData("sk-ant\napi03", AssistantSignInService.MalformedApiKeyMessage)]
    [InlineData("sk-ant\u0000api03", AssistantSignInService.MalformedApiKeyMessage)]
    public async Task AValueThatCannotBeAKey_IsRefused_AndNothingIsSaved(string value, string message)
    {
        AssistantSignInService service = Create();

        DomainValidationException exception = await Assert.ThrowsAsync<DomainValidationException>(() => service.SaveApiKeyAsync(value, Ct));

        Assert.Equal(message, exception.Message);
        Assert.Null(_settings.Current.Assistant.ApiKey);
        Assert.Equal(0, _saves);
    }

    [Fact]
    public async Task AKeyOfTheLongestLength_IsSaved_AndALongerOneRefused()
    {
        AssistantSignInService service = Create();

        await service.SaveApiKeyAsync(new string('k', AssistantSignInService.MaxApiKeyLength), Ct);
        DomainValidationException exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => service.SaveApiKeyAsync(new string('k', AssistantSignInService.MaxApiKeyLength + 1), Ct));

        Assert.Equal(AssistantSignInService.TooLongApiKeyMessage, exception.Message);
        Assert.Equal(AssistantSignInService.MaxApiKeyLength, service.GetCurrent().ApiKey?.Length);
    }

    [Fact]
    public async Task ARefusal_NeverRepeatsTheValue()
    {
        DomainValidationException exception = await Assert.ThrowsAsync<DomainValidationException>(() => Create().SaveApiKeyAsync("sk-ant secret-part", Ct));

        Assert.DoesNotContain("secret-part", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyTypedByHandIntoTheSettings_IsUsedAsItIs()
    {
        await _settings.SaveAsync(new AppSettings { Assistant = new AssistantSettings { ApiKey = " " + Key + " " } }, Ct);

        Assert.Equal(new AssistantSignIn(AssistantAuthentication.ApiKey, Key, null), Create().GetCurrent());
    }

    [Fact]
    public async Task AKeyEncryptedElsewhere_IsUnreadable()
    {
        await _settings.SaveAsync(new AppSettings { Assistant = new AssistantSettings { ApiKey = "dpapi:AAAA" } }, Ct);
        AssistantSignInService service = Create();

        Assert.True(service.HasApiKey);
        Assert.Equal(new AssistantSignIn(AssistantAuthentication.ApiKey, null, AssistantSignInService.UnreadableApiKeyMessage), service.GetCurrent());
    }

    [Fact]
    public async Task AnEmptyProtectedKey_CountsAsNoKey()
    {
        await _settings.SaveAsync(new AppSettings { Assistant = new AssistantSettings { ApiKey = "plain:" } }, Ct);

        Assert.Equal(AssistantSignInService.NoApiKeyMessage, Create().GetCurrent().Problem);
    }

    [Fact]
    public async Task RemovingTheKey_ClearsIt()
    {
        AssistantSignInService service = Create();
        await service.SaveApiKeyAsync(Key, Ct);

        await service.RemoveApiKeyAsync(Ct);

        Assert.Null(_settings.Current.Assistant.ApiKey);
        Assert.False(service.HasApiKey);
        Assert.Equal(AssistantSignInService.NoApiKeyMessage, service.GetCurrent().Problem);
    }

    [Fact]
    public async Task TheSubscription_NeedsNoKey_AndKeepsTheSavedOne()
    {
        AssistantSignInService service = Create();
        await service.SaveApiKeyAsync(Key, Ct);

        await service.UseAsync(AssistantAuthentication.Subscription, Ct);

        Assert.Equal(AssistantAuthentication.Subscription, service.Authentication);
        Assert.Equal(new AssistantSignIn(AssistantAuthentication.Subscription, null, null), service.GetCurrent());
        Assert.Equal("plain:" + Key, _settings.Current.Assistant.ApiKey);

        await service.UseAsync(AssistantAuthentication.ApiKey, Ct);

        Assert.Equal(Key, service.GetCurrent().ApiKey);
    }

    [Fact]
    public async Task NothingIsSaved_WhenNothingChanges()
    {
        AssistantSignInService service = Create();

        await service.UseAsync(AssistantAuthentication.ApiKey, Ct);
        await service.RemoveApiKeyAsync(Ct);

        Assert.Equal(0, _saves);
    }

    [Fact]
    public void KeyIsEncrypted_FollowsTheProtector()
    {
        Assert.False(Create(new PlainSecretProtector()).KeyIsEncrypted);
        Assert.True(Create(new EncryptingProtector()).KeyIsEncrypted);
    }

    [Fact]
    public async Task AnEncryptingProtector_KeepsTheKeyOutOfTheSettings()
    {
        AssistantSignInService service = Create(new EncryptingProtector());

        await service.SaveApiKeyAsync(Key, Ct);

        Assert.DoesNotContain(Key, _settings.Current.Assistant.ApiKey, StringComparison.Ordinal);
        Assert.Equal(Key, service.GetCurrent().ApiKey);
    }

    [Fact]
    public void ToString_NeverShowsTheKey()
    {
        AssistantSignIn signIn = new(AssistantAuthentication.ApiKey, Key, null);

        Assert.DoesNotContain(Key, signIn.ToString(), StringComparison.Ordinal);
        Assert.Contains("HasApiKey = True", signIn.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Stands in for DPAPI, which exists on Windows only: reverses the text behind the <c>dpapi:</c> prefix.</summary>
    private sealed class EncryptingProtector : ISecretProtector
    {
        public bool IsEncrypted => true;

        public string Protect(string plainText) => SecretFormat.DpapiPrefix + Reverse(plainText);

        public string Unprotect(string protectedText)
            => protectedText.StartsWith(SecretFormat.DpapiPrefix, StringComparison.Ordinal)
                ? Reverse(protectedText[SecretFormat.DpapiPrefix.Length..])
                : throw new StorageException("The stored secret has an unknown format.");

        private static string Reverse(string text)
        {
            char[] characters = text.ToCharArray();
            Array.Reverse(characters);
            return new string(characters);
        }
    }
}
