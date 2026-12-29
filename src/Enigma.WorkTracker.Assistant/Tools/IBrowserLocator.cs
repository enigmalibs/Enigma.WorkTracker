namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>Finds a Chromium-based browser able to print a page to PDF headlessly.</summary>
public interface IBrowserLocator
{
    /// <summary>The browser executable, or <see langword="null"/> when none is found.</summary>
    string? Locate();
}
