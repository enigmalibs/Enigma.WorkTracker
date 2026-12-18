using System;
using System.Reflection;

namespace Enigma.WorkTracker.Core.Diagnostics;

/// <summary>The identity of the product, as the user is shown it: its name, and which build of it is running.</summary>
public static class ProductInformation
{
    /// <summary>
    /// The product's name in words, as every surface that names the product shows it: the window's title, the
    /// messages and the About dialog.
    /// </summary>
    /// <remarks>
    /// Not the technical name <c>Enigma.WorkTracker</c>, which stays for what a rename would break: the data
    /// folder, the environment variable, the assemblies, the executable and the installer's file name.
    /// </remarks>
    public const string DisplayName = "Enigma Work Tracker";

    // Read once from this assembly rather than the entry assembly: Core, Assistant and Desktop carry one version
    // between them (Directory.Build.props), and under a test host the entry assembly is the runner.
    private static readonly ProductVersion Product = ProductVersion.From(
        typeof(ProductInformation).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
        FallbackVersion());

    /// <summary>Gets the version of the running build, without the source revision the SDK appends.</summary>
    public static string Version => Product.Version;

    /// <summary>
    /// Gets the short commit this build was cut from, or <see langword="null"/> when it recorded none (a build from
    /// a source drop rather than from the repository).
    /// </summary>
    public static string? BuildSha => Product.BuildSha;

    /// <summary>Gets the copyright notice the build stamps on the assembly, or an empty string when it carries none.</summary>
    public static string Copyright { get; } =
        typeof(ProductInformation).Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright?.Trim() ?? string.Empty;

    // The plain assembly version, trimmed to three components: the fourth is a zero nobody wrote.
    private static string? FallbackVersion()
    {
        Version? version = typeof(ProductInformation).Assembly.GetName().Version;
        return version is null ? null : version.ToString(version.Build >= 0 ? 3 : 2);
    }
}
