namespace Enigma.WorkTracker.Core.Diagnostics;

/// <summary>The identity of the product, as the user is shown it.</summary>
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
}
