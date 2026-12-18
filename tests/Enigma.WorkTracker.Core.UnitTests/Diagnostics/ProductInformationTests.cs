using System;
using System.IO;
using System.Linq;
using Enigma.WorkTracker.Core.Diagnostics;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Diagnostics;

public sealed class ProductInformationTests
{
    [Fact]
    public void DisplayName_IsTheProductInWords()
        => Assert.Equal("Enigma Work Tracker", ProductInformation.DisplayName);

    // The packaging names the product in files no compiler links to the code: they must not drift apart.
    [Fact]
    public void TheLinuxDesktopEntry_IsNamedAfterTheDisplayName()
    {
        string entry = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "packaging", "linux", "enigma-work-tracker.desktop.in"));

        string name = entry.Split('\n').Select(line => line.TrimEnd('\r')).Single(line => line.StartsWith("Name=", StringComparison.Ordinal));
        Assert.Equal("Name=" + ProductInformation.DisplayName, name);
    }

    [Fact]
    public void TheWindowsInstaller_IsNamedAfterTheDisplayName()
    {
        string script = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "packaging", "windows", "buildmsi.ps1"));

        Assert.Contains($"$ProductName = '{ProductInformation.DisplayName}'", script, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Enigma.WorkTracker.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Enigma.WorkTracker.slnx was not found above " + AppContext.BaseDirectory);
    }
}
