using System;
using System.IO;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Composition;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Composition;

public sealed class StartupLogTests
{
    [Fact]
    public void TheFirstLine_SaysWhatRan_ButNotWhereTheDatabaseIs_NorASecret()
    {
        AppPaths paths = new(Path.Combine(Path.GetTempPath(), "worktracker-home"));
        AppSettings settings = new()
        {
            Storage = new StorageSettings { Provider = StorageProviderKind.PostgreSql, ConnectionString = "Host=db.example;Database=ledger;Password=hunter2" },
            Assistant = new AssistantSettings { FileAccess = AssistantFileAccess.AppDirectory, Authentication = AssistantAuthentication.ApiKey, ApiKey = "sk-ant-secret" },
        };
        RecordingLogger<App> log = new();

        log.LogStarting(settings, paths);

        (LogLevel level, string message, _) = Assert.Single(log.Entries);
        Assert.Equal(LogLevel.Information, level);
        foreach (string expected in new[] { ProductInformation.Version, paths.RootDirectory, "storage PostgreSql", "file access AppDirectory", "sign-in ApiKey" })
        {
            Assert.Contains(expected, message, StringComparison.Ordinal);
        }

        foreach (string hidden in new[] { "db.example", "ledger", "hunter2", "sk-ant" })
        {
            Assert.DoesNotContain(hidden, message, StringComparison.Ordinal);
        }
    }
}
