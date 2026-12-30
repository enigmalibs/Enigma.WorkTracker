using System;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>The prefixes that mark a protected value.</summary>
public static class SecretFormat
{
    public const string DpapiPrefix = "dpapi:";
    public const string PlainPrefix = "plain:";

    /// <summary><see langword="true"/> when the value carries one of the known prefixes.</summary>
    public static bool IsProtected(string? value)
        => value is not null
           && (value.StartsWith(DpapiPrefix, StringComparison.Ordinal) || value.StartsWith(PlainPrefix, StringComparison.Ordinal));

    internal static StorageException UnknownFormat() => new("The stored secret has an unknown format.");
}
