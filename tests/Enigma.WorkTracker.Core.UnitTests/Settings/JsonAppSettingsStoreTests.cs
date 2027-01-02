using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Settings;

public sealed class JsonAppSettingsStoreTests : IDisposable
{
    private readonly AppPaths _paths;

    // Past midnight where the user is, the day before in UTC.
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 29, 22, 30, 5, TimeSpan.Zero), TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(3), null, null));

    public JsonAppSettingsStoreTests()
    {
        _paths = new AppPaths(Path.Combine(Path.GetTempPath(), "worktracker-settings-" + Guid.NewGuid().ToString("N")));
        _paths.EnsureCreated();
    }

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_UsesDefaults()
    {
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(new AppSettings(), store.Current);
    }

    [Fact]
    public async Task Save_ThenNewInstanceLoads_TheSameValue()
    {
        JsonAppSettingsStore store = CreateStore();
        bool changed = false;
        store.Changed += (_, _) => changed = true;

        await store.SaveAsync(new AppSettings { Theme = AppTheme.Dark }, TestContext.Current.CancellationToken);

        Assert.True(changed);
        Assert.Equal(AppTheme.Dark, store.Current.Theme);
        JsonAppSettingsStore reopened = CreateStore();
        reopened.Load();
        Assert.Equal(AppTheme.Dark, reopened.Current.Theme);
        Assert.Contains("\"theme\": \"Dark\"", await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_WritesAFile_OnlyTheOwnerCanOpen()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no Unix file modes.");
        WriteShared(_paths.SettingsFilePath, "{}");
        WriteShared(_paths.SettingsFilePath + ".tmp", "left over by a crash");

        await CreateStore().SaveAsync(new AppSettings(), TestContext.Current.CancellationToken);

        Assert.Equal(OwnerFile, ModeOf(_paths.SettingsFilePath));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{ this is not json")]
    public void Load_ClosesAnExistingFile_ToOtherUsers(string content)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no Unix file modes.");
        WriteShared(_paths.SettingsFilePath, content);

        CreateStore().Load();

        Assert.Equal(OwnerFile, ModeOf(Assert.Single(Directory.GetFiles(_paths.RootDirectory, "settings.json*"))));
    }

    private const UnixFileMode OwnerFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private static UnixFileMode ModeOf(string path) => OperatingSystem.IsWindows() ? UnixFileMode.None : File.GetUnixFileMode(path);

    private static void WriteShared(string path, string content)
    {
        File.WriteAllText(path, content);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, OwnerFile | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        }
    }

    [Fact]
    public void Load_InvalidFile_IsRenamed_AndDefaultsAreUsed()
    {
        File.WriteAllText(_paths.SettingsFilePath, "{ this is not json");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(new AppSettings(), store.Current);
        Assert.False(File.Exists(_paths.SettingsFilePath));
        string renamed = Assert.Single(Directory.GetFiles(_paths.RootDirectory, "settings.json.invalid-*"));
        Assert.Equal("settings.json.invalid-20261230013005", Path.GetFileName(renamed));
        Assert.Equal("{ this is not json", File.ReadAllText(renamed));
    }

    [Fact]
    public async Task AFileThatCannotBeRead_IsReported_AndNeverReplaced()
    {
        const string content = """{ "theme": "Dark" }""";
        File.WriteAllText(_paths.SettingsFilePath, content);
        RecordingLogger<JsonAppSettingsStore> log = new();
        JsonAppSettingsStore store = new(_paths, _time, log);
        using (new FileStream(_paths.SettingsFilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            store.Load();
        }

        Assert.Equal(new AppSettings(), store.Current);
        Assert.NotNull(store.LoadFailure);
        Assert.IsType<IOException>(store.LoadFailure.InnerException, exactMatch: false);
        Assert.Contains(_paths.SettingsFilePath, store.LoadFailure.Message, StringComparison.Ordinal);
        (LogLevel level, string _, Exception? logged) = Assert.Single(log.Entries);
        Assert.Equal((LogLevel.Error, store.LoadFailure), (level, logged));

        // The file is free again, but what is in memory is still not the user's.
        StorageException refused = await Assert.ThrowsAsync<StorageException>(
            () => store.SaveAsync(new AppSettings { Theme = AppTheme.Light }, TestContext.Current.CancellationToken));
        Assert.Contains("Restart", refused.Message, StringComparison.Ordinal);
        Assert.Equal(new AppSettings(), store.Current);
        Assert.Equal(content, await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken));

        store.Load();
        Assert.Null(store.LoadFailure);
        Assert.Equal(AppTheme.Dark, store.Current.Theme);
        await store.SaveAsync(store.Current, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AnInvalidFileThatCannotBeRenamed_IsReported_AndNeverReplaced()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no Unix file modes.");
            return;
        }

        File.WriteAllText(_paths.SettingsFilePath, "{ this is not json");
        JsonAppSettingsStore store = CreateStore();
        UnixFileMode mode = File.GetUnixFileMode(_paths.RootDirectory);
        File.SetUnixFileMode(_paths.RootDirectory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            store.Load();
        }
        finally
        {
            File.SetUnixFileMode(_paths.RootDirectory, mode);
        }

        Assert.Equal(new AppSettings(), store.Current);
        Assert.IsType<UnauthorizedAccessException>(store.LoadFailure?.InnerException);
        await Assert.ThrowsAsync<StorageException>(() => store.SaveAsync(new AppSettings(), TestContext.Current.CancellationToken));
        Assert.Equal("{ this is not json", await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Load_NullSections_FallBackToTheirDefaults()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "theme": "Dark", "shell": null, "storage": null, "reminders": null, "assistant": null }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(new AppSettings { Theme = AppTheme.Dark, Assistant = new AssistantSettings { Authentication = AssistantAuthentication.Subscription } }, store.Current);
        Assert.Equal(3, store.Current.Reminders.DueSoonDays);
        Assert.Equal("opus", store.Current.Assistant.Model);
    }

    [Fact]
    public async Task ShellSettings_RoundTrip_AndAFileWithoutThem_ReadsAsTheDefaults()
    {
        ShellSettings shell = new() { NavigationSide = NavigationBarSide.Top, NavigationStyle = NavigationBarStyle.LargeIconWithTitle, ShowIcon = false, ShowAboutButton = false };
        await CreateStore().SaveAsync(new AppSettings { Shell = shell }, TestContext.Current.CancellationToken);
        JsonAppSettingsStore store = CreateStore();

        store.Load();
        Assert.Equal(shell, store.Current.Shell);

        File.WriteAllText(_paths.SettingsFilePath, """{ "theme": "Dark" }""");
        store.Load();
        Assert.Equal(new ShellSettings(), store.Current.Shell);
        Assert.Equal((NavigationBarSide.Left, NavigationBarStyle.SmallIconWithTooltip, true), (store.Current.Shell.NavigationSide, store.Current.Shell.NavigationStyle, store.Current.Shell.ShowSettingsButton));
    }

    [Fact]
    public void Load_ANullModel_FallsBackToTheDefaultModel()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "assistant": { "claudeExecutablePath": "C:\\claude.exe", "model": null } }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(new AssistantSettings { ClaudeExecutablePath = @"C:\claude.exe", Authentication = AssistantAuthentication.Subscription }, store.Current.Assistant);
    }

    [Fact]
    public async Task StorageSettings_WithSqlServerAndAConnectionString_RoundTrip()
    {
        StorageSettings storage = new()
        {
            Provider = StorageProviderKind.SqlServer,
            ConnectionString = "Server=localhost;Database=worktracker;Trusted_Connection=True;TrustServerCertificate=True",
        };
        JsonAppSettingsStore store = CreateStore();

        await store.SaveAsync(new AppSettings { Storage = storage }, TestContext.Current.CancellationToken);

        JsonAppSettingsStore reopened = CreateStore();
        reopened.Load();
        Assert.Equal(storage, reopened.Current.Storage);
        Assert.Contains("\"provider\": \"SqlServer\"", await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_AnAssistantSectionWithoutFileAccess_LeavesItOff()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "assistant": { "model": "sonnet" } }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(AssistantFileAccess.None, store.Current.Assistant.FileAccess);
        Assert.Equal(AssistantFileAccess.None, new AppSettings().Assistant.FileAccess);
    }

    [Theory]
    [InlineData(AssistantFileAccess.None, "None")]
    [InlineData(AssistantFileAccess.AppDirectory, "AppDirectory")]
    [InlineData(AssistantFileAccess.Unlimited, "Unlimited")]
    public async Task FileAccess_RoundTrips_AsAString(AssistantFileAccess access, string written)
    {
        JsonAppSettingsStore store = CreateStore();

        await store.SaveAsync(new AppSettings { Assistant = new AssistantSettings { FileAccess = access } }, TestContext.Current.CancellationToken);

        JsonAppSettingsStore reopened = CreateStore();
        reopened.Load();
        Assert.Equal(access, reopened.Current.Assistant.FileAccess);
        Assert.Contains($"\"fileAccess\": \"{written}\"", await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public void Defaults_PutTheTopicSectionsSideBySide()
    {
        Assert.Equal(TopicSplitOrientation.SideBySide, new AppSettings().TopicSplit);
    }

    [Fact]
    public async Task TopicSplit_RoundTrips_AsAString()
    {
        JsonAppSettingsStore store = CreateStore();

        await store.SaveAsync(new AppSettings { TopicSplit = TopicSplitOrientation.Stacked }, TestContext.Current.CancellationToken);

        JsonAppSettingsStore reopened = CreateStore();
        reopened.Load();
        Assert.Equal(TopicSplitOrientation.Stacked, reopened.Current.TopicSplit);
        Assert.Contains("\"topicSplit\": \"Stacked\"", await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_AFileWithoutTopicSplit_PutsTheSectionsSideBySide()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "theme": "Dark", "reminders": { "dueSoonDays": 5 } }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(TopicSplitOrientation.SideBySide, store.Current.TopicSplit);
        Assert.Equal(AppTheme.Dark, store.Current.Theme);
    }

    [Fact]
    public void Load_UnknownProperties_AreIgnored()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "theme": "Light", "somethingElse": 42 }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(AppTheme.Light, store.Current.Theme);
    }

    [Fact]
    public void AFirstUse_SignsInWithAnApiKey()
    {
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(AssistantAuthentication.ApiKey, store.Current.Assistant.Authentication);
        Assert.Null(store.Current.Assistant.ApiKey);
        Assert.Equal(AssistantAuthentication.ApiKey, new AppSettings().Assistant.Authentication);
    }

    [Theory]
    [InlineData(AssistantAuthentication.ApiKey, "ApiKey")]
    [InlineData(AssistantAuthentication.Subscription, "Subscription")]
    public async Task Authentication_AndTheProtectedKey_RoundTrip(AssistantAuthentication authentication, string written)
    {
        AssistantSettings assistant = new() { Authentication = authentication, ApiKey = "plain:sk-ant-test" };
        JsonAppSettingsStore store = CreateStore();

        await store.SaveAsync(new AppSettings { Assistant = assistant }, TestContext.Current.CancellationToken);

        JsonAppSettingsStore reopened = CreateStore();
        reopened.Load();
        Assert.Equal(assistant, reopened.Current.Assistant);
        string json = await File.ReadAllTextAsync(_paths.SettingsFilePath, TestContext.Current.CancellationToken);
        Assert.Contains($"\"authentication\": \"{written}\"", json, StringComparison.Ordinal);
        Assert.Contains("\"apiKey\": \"plain:sk-ant-test\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_AFileFromBeforeTheSignInChoice_KeepsTheSubscription()
    {
        // What 2.0.0 wrote: an assistant section with no "authentication" value.
        File.WriteAllText(
            _paths.SettingsFilePath,
            """{ "theme": "Dark", "assistant": { "claudeExecutablePath": null, "model": "sonnet", "fileAccess": "AppDirectory" } }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(
            new AssistantSettings { Model = "sonnet", FileAccess = AssistantFileAccess.AppDirectory, Authentication = AssistantAuthentication.Subscription },
            store.Current.Assistant);
    }

    [Theory]
    [InlineData("""{ "theme": "Dark" }""")]
    [InlineData("""{ "assistant": null }""")]
    [InlineData("""{ "assistant": { } }""")]
    [InlineData("null")]
    public void Load_AFileWithoutTheSignIn_KeepsTheSubscription(string json)
    {
        File.WriteAllText(_paths.SettingsFilePath, json);
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(AssistantAuthentication.Subscription, store.Current.Assistant.Authentication);
    }

    [Fact]
    public void Load_AFileThatSaysApiKey_KeepsTheApiKey()
    {
        File.WriteAllText(_paths.SettingsFilePath, """{ "assistant": { "authentication": "ApiKey" } }""");
        JsonAppSettingsStore store = CreateStore();

        store.Load();

        Assert.Equal(AssistantAuthentication.ApiKey, store.Current.Assistant.Authentication);
    }

    [Fact]
    public async Task Save_ToAFileThatCannotBeWritten_SaysSo_AndKeepsTheSettings()
    {
        JsonAppSettingsStore store = CreateStore();
        Directory.CreateDirectory(_paths.SettingsFilePath + ".tmp");

        StorageException error = await Assert.ThrowsAsync<StorageException>(
            () => store.SaveAsync(new AppSettings { Theme = AppTheme.Dark }, TestContext.Current.CancellationToken));

        Assert.StartsWith("The settings file could not be written: ", error.Message, StringComparison.Ordinal);
        Assert.NotNull(error.InnerException);
        Assert.Equal(new AppSettings(), store.Current);
    }

    [Fact]
    public async Task Save_LeavesNoTemporaryFile()
    {
        JsonAppSettingsStore store = CreateStore();

        await store.SaveAsync(new AppSettings { Theme = AppTheme.Light }, TestContext.Current.CancellationToken);
        await store.SaveAsync(new AppSettings { Theme = AppTheme.Dark }, TestContext.Current.CancellationToken);

        Assert.True(File.Exists(_paths.SettingsFilePath));
        Assert.Empty(Directory.GetFiles(_paths.RootDirectory, "*.tmp"));
    }

    private JsonAppSettingsStore CreateStore() => new(_paths, _time, NullLogger<JsonAppSettingsStore>.Instance);
}
