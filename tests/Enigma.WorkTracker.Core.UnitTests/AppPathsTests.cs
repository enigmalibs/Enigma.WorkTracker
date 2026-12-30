using System;
using System.IO;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests;

public sealed class AppPathsTests
{
    [Fact]
    public void SubPaths_DeriveFromRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "worktracker-paths-" + Guid.NewGuid().ToString("N"));

        AppPaths paths = new(root);

        Assert.Equal(Path.GetFullPath(root), paths.RootDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "settings.json"), paths.SettingsFilePath);
        Assert.Equal(Path.Combine(paths.RootDirectory, "data"), paths.DefaultDataDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "assistant"), paths.AssistantDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "logs"), paths.LogsDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "files"), paths.FilesDirectory);
    }

    [Fact]
    public void EnsureCreated_CreatesTheFiveDirectories()
    {
        string root = Path.Combine(Path.GetTempPath(), "worktracker-paths-" + Guid.NewGuid().ToString("N"));
        AppPaths paths = new(root);
        try
        {
            paths.EnsureCreated();

            Assert.True(Directory.Exists(paths.RootDirectory));
            Assert.True(Directory.Exists(paths.DefaultDataDirectory));
            Assert.True(Directory.Exists(paths.AssistantDirectory));
            Assert.True(Directory.Exists(paths.LogsDirectory));
            Assert.True(Directory.Exists(paths.FilesDirectory));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsEmptyRoot(string root)
    {
        Assert.Throws<ArgumentException>(() => new AppPaths(root));
    }

    [Fact]
    public void CreateDefault_UsesTheHomeEnvironmentVariable_WhenItIsSet()
    {
        string root = Path.Combine(Path.GetTempPath(), "worktracker-home-" + Guid.NewGuid().ToString("N"));
        string? previous = Environment.GetEnvironmentVariable(AppPaths.HomeEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(AppPaths.HomeEnvironmentVariable, root);

            AppPaths paths = AppPaths.CreateDefault();

            Assert.Equal("ENIGMA_WORKTRACKER_HOME", AppPaths.HomeEnvironmentVariable);
            Assert.Equal(Path.GetFullPath(root), paths.RootDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AppPaths.HomeEnvironmentVariable, previous);
        }
    }

    [Fact]
    public void CreateDefault_UsesTheApplicationDataFolder_WhenTheVariableIsNotSet()
    {
        string? previous = Environment.GetEnvironmentVariable(AppPaths.HomeEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(AppPaths.HomeEnvironmentVariable, null);

            AppPaths paths = AppPaths.CreateDefault();

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            Assert.Equal(Path.GetFullPath(Path.Combine(appData, "Enigma.WorkTracker")), paths.RootDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AppPaths.HomeEnvironmentVariable, previous);
        }
    }

    [Fact]
    public void EnsureCreated_OpensNewFolders_ToTheOwnerOnly()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no Unix file modes.");
        string root = Path.Combine(Path.GetTempPath(), "worktracker-paths-" + Guid.NewGuid().ToString("N"));
        AppPaths paths = new(root);
        try
        {
            paths.EnsureCreated();

            Assert.All(
                [paths.RootDirectory, paths.DefaultDataDirectory, paths.AssistantDirectory, paths.FilesDirectory, paths.LogsDirectory],
                directory => Assert.Equal(OwnerFolder, ModeOf(directory)));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(true, OwnerFolder)]
    [InlineData(false, SharedFolder)]
    public void EnsureCreated_ClosesAnExistingHome_OnlyWhenTheApplicationChoseIt(bool isDefaultRoot, UnixFileMode expected)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no Unix file modes.");
        string root = Path.Combine(Path.GetTempPath(), "worktracker-paths-" + Guid.NewGuid().ToString("N"));
        AppPaths paths = new(root, isDefaultRoot);
        try
        {
            CreateShared(paths.RootDirectory);
            CreateShared(paths.DefaultDataDirectory);

            paths.EnsureCreated();

            Assert.Equal(expected, ModeOf(paths.RootDirectory));
            Assert.Equal(expected, ModeOf(paths.DefaultDataDirectory));
            Assert.Equal(OwnerFolder, ModeOf(paths.LogsDirectory));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private const UnixFileMode OwnerFolder = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private const UnixFileMode SharedFolder = OwnerFolder | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private static UnixFileMode ModeOf(string path) => OperatingSystem.IsWindows() ? UnixFileMode.None : File.GetUnixFileMode(path);

    private static void CreateShared(string path)
    {
        Directory.CreateDirectory(path);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, SharedFolder);
        }
    }
}
