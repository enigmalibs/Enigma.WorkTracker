using System;

namespace Enigma.WorkTracker.Core.Diagnostics;

/// <summary>
/// The product version as the application states it: the version the user is told, and the source revision the
/// build was cut from, when the build recorded one.
/// </summary>
/// <param name="Version">The version, never empty.</param>
/// <param name="BuildSha">The short source revision, or <see langword="null"/> when the build stamped none.</param>
/// <remarks>
/// Apart from <see cref="ProductInformation"/> because the parsing is the part worth testing: that class reads the
/// running assembly, which a test cannot vary, while <see cref="From"/> is a pure function of two strings.
/// </remarks>
public readonly record struct ProductVersion(string Version, string? BuildSha)
{
    /// <summary>What <see cref="From"/> reports when nothing usable was given: a version is always shown.</summary>
    public const string Unknown = "0.0.0";

    /// <summary>How many characters of a source revision are kept: the length git abbreviates to.</summary>
    private const int ShaLength = 7;

    /// <summary>Reads an <c>AssemblyInformationalVersion</c> value.</summary>
    /// <param name="informationalVersion">
    /// <c>X.Y.Z</c>, or <c>X.Y.Z+&lt;sha&gt;</c> when the build recorded the source revision, which the SDK does in a
    /// git checkout.
    /// </param>
    /// <param name="fallbackVersion">
    /// What to report when <paramref name="informationalVersion"/> says nothing usable: the plain assembly version.
    /// May itself be <see langword="null"/>.
    /// </param>
    /// <returns>The version to show, and the short revision when there was one.</returns>
    /// <remarks>
    /// The version is everything before the first <c>+</c>, verbatim (a pre-release such as <c>1.2.0-rc.1</c>
    /// included). It falls back rather than throwing: a missing attribute must not keep the About dialog from
    /// opening.
    /// </remarks>
    public static ProductVersion From(string? informationalVersion, string? fallbackVersion)
    {
        string candidate = informationalVersion?.Trim() ?? string.Empty;
        if (candidate.Length > 0)
        {
            int separator = candidate.IndexOf('+', StringComparison.Ordinal);
            string version = separator < 0 ? candidate : candidate[..separator];
            if (version.Length > 0)
            {
                return new ProductVersion(version, Shorten(separator < 0 ? null : candidate[(separator + 1)..]));
            }
        }

        string fallback = fallbackVersion?.Trim() ?? string.Empty;
        return new ProductVersion(fallback.Length > 0 ? fallback : Unknown, null);
    }

    // A shorter revision is kept whole.
    private static string? Shorten(string? revision)
    {
        string trimmed = revision?.Trim() ?? string.Empty;
        return trimmed.Length switch
        {
            0 => null,
            <= ShaLength => trimmed,
            _ => trimmed[..ShaLength],
        };
    }
}
